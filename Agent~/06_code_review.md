# コードレビュー（既存実装）

2026-07-02 時点のコードを一通り読み、見つかった問題点・改善点をまとめる。優先度は「実際の挙動を壊しうるか」で判断している。

---

## 🔴 重要

### 1. `.gitignore` が `*.meta` を全面除外しており、.meta ファイルが1つもコミットされていない
- 該当: [.gitignore](.gitignore) の `*.meta` 行
- `git ls-files` で確認したところ、`Editor.meta` / `ModelStats.meta` / `package.json.meta` は元より、`Editor/` 配下の全 `.cs.meta`・`.asmdef.meta`・フォルダの `.meta` が **1件もリポジトリに存在しない**。
- Unity ではアセットの GUID は `.meta` ファイルに保存され、これが安定していないと「別マシンで clone した瞬間に全アセットの GUID が再生成される」問題が起きる。特に `ModelStats/Animation/tst0.mat` や `New Animation.anim` のように **GUID 参照で結びついているテストアセット** は、clone 先で `.meta` が再生成されると参照が切れる（`New Animation.anim` の Object Reference カーブが `tst0.mat`/`tst1.mat` を見失う）。
- UPMパッケージとして配布する前提（`02_Archtecture.md`）なので、`.meta` の欠落は「Package Managerで他プロジェクトに追加し直すたびにGUIDが変わる」＝**他のシーン/プレハブからの参照が壊れるリスク**に直結する。
- 対応案: `.gitignore` から `*.meta` を削除し、既存の全アセットに対して Unity 上で一度再インポートさせて `.meta` を生成した上で `git add -A` でコミットする（Unity公式のバージョン管理ガイドどおり、`Library/` や `Temp/` は無視するが `*.meta` は必ずコミットする）。

### 2. `ModelStatsEngine` のキャッシュ命中判定が GameObject **名前の文字列比較**になっている
- 該当: [Editor/Core/ModelStatsEngine.cs:111-116](Editor/Core/ModelStatsEngine.cs#L111-L116)（`GetOrCalculate`）、[Editor/Core/RootCache.cs:19](Editor/Core/RootCache.cs#L19)（`RootTag`）
  ```csharp
  if (_cache != null && _cache.RootTag == root.name) { return; }
  ```
- `RootTag` は `root.name` の文字列で、GameObject の同一性ではなく「名前が同じかどうか」でキャッシュ再利用を判断している。
- 兄弟関係にない2体のアバター（別コンテナ配下）がたまたま同名（"Avatar", "Body" など、複製してリネームし忘れたケースはよくある）の場合、片方を選択して計算した直後にもう片方を選択すると、**別オブジェクトなのにキャッシュヒットしたと判定され、古い（無関係な）統計がそのまま表示され続ける**。名前を変えない限り再計算されないため、ユーザーが気づきにくい形で誤った頂点数/マテリアル一覧が出る。
- 対応案: 判定を `root.GetInstanceID()` ベースに変更する（`RootTag` は表示用に残してもよいが、キャッシュ命中の可否には使わない）。これは後述の「複数アバターの同時キャッシュ」（[08_refactor_review.md](08_refactor_review.md)参照）とセットで直すと良い。

---

## 🟡 中

### 3. 設計ドキュメントと実装が乖離している（"実装済み"のはずの機能が実際には存在しない）
- [Agent~/01_project_overview.md](01_project_overview.md) と [Agent~/02_Archtecture.md](02_Archtecture.md)（内容が同一の [05_pre_created.md](05_pre_created.md) も同様）には、未知コンポーネントをリフレクションで再帰走査する `GenericReflectionCollector`、および「複数アバター混在時の警告表示」が **✅ 実装済み・設計確定** として記載されている。
- 実際のコードには `MeshCollector` / `AnimationCollector` / `TextureAnalyzer` / `ModularAvatarCollector` の4つの Collector しか存在せず、いずれも既知コンポーネント専用。汎用リフレクション経路は未実装（`GenericReflectionCollector` で grep しても `05_pre_created.md` 内の記述しかヒットしない）。
- 複数アバター混在警告（`console.warnicon.sml` 等）も grep で該当コードが見つからない。
- → 現状、**未知のコンポーネント/ScriptableObject内に隠れたテクスチャ参照は一切拾えない**（VRAM・テクスチャ一覧が過小評価される可能性がある）。今後 PhysBone/Contact/Constraint 対応を追加する前に、ドキュメントの実態への合わせ込み（✅→📅への格下げ、または実装）を検討したい。

### 4. `IStatModifier` / `IAddonData` が定義のみで実装ゼロ（未使用の拡張点）
- [Editor/Core/IStatModifier.cs](Editor/Core/IStatModifier.cs) と [Editor/Core/IAddonData.cs](Editor/Core/IAddonData.cs) はどちらもインターフェースのみ定義されており、grep した限り実装クラスが1つもない。
- `NodeStats.Modified` は現状常に `Default` と同値（`ApplyFinalModifiers` が回す `_modifiers` が空リストのため）。AAO/LAC の削減量表示は `NdmfBuildHelper` によるフル NDMF ビルド実行（実測値の差分）で実現されており、`IStatModifier`（軽量な推定値差し替え）は使われていない。
- 悪いことではない（むしろ今回追加する PhysBone/Contact/Constraint 等の新規統計は `IAddonData` にそのまま乗せられる設計になっている＝拡張性は保たれている）が、「使われる予定のない抽象」を放置すると将来「これは何のためにあるのか」が分からなくなる。`LAC_MEMORY_ESTIMATION` バージョン定義（asmdef に既に存在、[Editor/net.bekobeko.modelstatsviewer.editor.asmdef:48](Editor/net.bekobeko.modelstatsviewer.editor.asmdef#L48)）を使った軽量推定 `IStatModifier` の実装、といった具体的な使い道をタスク化するか、当面使わないなら役割をコメントで明記しておくことを推奨。

### 5. ローカライズ言語フォルダに重複ファイルが残っている
- `Editor/Localization/en/ndmf.json` と `Editor/Localization/en/en_ndmf.json`、`Editor/Localization/ja/ndmf.json` と `Editor/Localization/ja/ja_ndmf.json` が両方存在し、キーが重複している（プレフィックス無しの `ndmf.json` 側が `NDMF.DiffVertices` 等の分だけ多い＝あとから追加した内容が正式な命名規則のファイルに反映されていない）。
- `Localization.LoadLanguage` は言語フォルダ内の `*.json` を全部読み込むため両方ロードされる。`Directory.GetFiles` の順序は保証されないため、キーが重複した場合に「どちらの値が最終的に勝つか」が環境依存になる。
- 対応: 命名規則から外れている `ndmf.json`（プレフィックス無し）を削除し、`en_ndmf.json` / `ja_ndmf.json` 側に不足分（`NDMF.DiffVertices` 等）をマージする。

---

## 🟢 軽微

### 6. `ModelStatsInspectorGUI.DrawStatisticsUI` の EditorOnly 判定が冗長
- [Editor/ModelStatsInspectorGUI.cs:101](Editor/ModelStatsInspectorGUI.cs#L101)
  ```csharp
  if (target.CompareTag("EditorOnly") || currentStats.IsEditorOnly)
  ```
- `NodeStats.IsEditorOnly` は `TraverseAndCollect` 内で既に `parentIsEditorOnly || go.CompareTag("EditorOnly")` として計算済み（[Editor/Core/ModelStatsEngine.cs:126](Editor/Core/ModelStatsEngine.cs#L126)）なので、`target.CompareTag("EditorOnly")` は常に `currentStats.IsEditorOnly` に包含される。実害はないが `currentStats.IsEditorOnly` のみで良い。

### 7. `ModelStatsUtility.GetTexturesFromMaterial` / `GetTexturePropertyName` がシェーダーの全プロパティを毎回舐める
- [Editor/Core/ModelStatsUtility.cs:60-107](Editor/Core/ModelStatsUtility.cs#L60-L107)
- `TextureAnalyzer` はノードごとに呼ばれるため、同じマテリアル・同じシェーダーに対して `ShaderUtil.GetPropertyCount`/`GetPropertyName` を何度も再実行している。ノード数が多い大きめのアバターでは無視できない再計算になりうる。`Dictionary<Shader, string[]>` 等でプロパティ名一覧をキャッシュすると軽くなる。

### 8. `TextureItemDrawer` がインスペクタ表示中に直接インポート設定を書き換える
- [Editor/UI/Texture/TextureItemDrawer.cs:69-93](Editor/UI/Texture/TextureItemDrawer.cs#L69-L93)
- 「統計を見るだけ」のパネルに見えて、`maxTextureSize` / `textureCompression` を変更すると即座に `SaveAndReimport()` される。そのテクスチャを使う全アセットに影響する破壊的変更であり、意図的な機能だとは思うが確認なしに実行される。仕様として問題なければそのままでよいが、共有アセットへの直接書き込みである点は認識しておきたい。

---

## 次アクション
- 🔴 の2件（`.meta`未コミット、キャッシュのバグ）は [04_current_task.md](04_current_task.md) に高優先度タスクとして追加した。
- 構造・設計に関する提案は [08_refactor_review.md](08_refactor_review.md) にまとめた。
