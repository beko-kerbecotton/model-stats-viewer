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

### 3. ~~設計ドキュメントと実装が乖離している~~ → 対応済み（2026-07-02）
- 当初の指摘: `Agent~/05_pre_created.md`（当時存在。現在は削除済み）に、未知コンポーネントをリフレクションで再帰走査する `GenericReflectionCollector`、および「複数アバター混在時の警告表示」が **✅ 実装済み・設計確定** と記載されていたが、実際のコードには存在しなかった。
  - 訂正: `01_project_overview.md`/`02_Archtecture.md`/`05_pre_created.md`が「内容同一」と書いたのは本レビューの誤りで、実際は `05_pre_created.md` のみが該当のロードマップ内容を持っていた。
- 対応として `05_pre_created.md` は削除し、内容を精査した上で `02_Archtecture.md` の「実装状況」セクションに統合、`01_project_overview.md` の該当箇所にも実装済み/未実装の注記を追加した。`GenericReflectionCollector`（未知コンポーネントの汎用走査）は依然未実装であることを明記済み。

### 4. `IStatModifier` は依然未実装／`IAddonData` は多数実装済みに更新
- [Editor/Core/IStatModifier.cs](Editor/Core/IStatModifier.cs) は引き続き実装クラスが1つもない（AAO/LAC の削減量表示は `NdmfBuildHelper` によるフル NDMF ビルド実行の実測差分で実現されており、軽量推定の`IStatModifier`は使われていない）。使う予定が無いなら役割をコメントで明記するか、`LAC_MEMORY_ESTIMATION`を使った軽量推定の実装をタスク化することを推奨、という指摘は継続。
- [Editor/Core/IAddonData.cs](Editor/Core/IAddonData.cs) は、今回追加した PhysBone/Contact/Constraint/その他Performance Rank項目/アセットヘルス/Expression Parameter使用量/ダウンロードサイズの各Addonデータで実装済みとなった。想定どおり、コア（`ModelStatsEngine`/`NodeStats`）に変更を入れずに新統計を追加できる拡張点として機能している。

### 5. ~~ローカライズ言語フォルダに重複ファイルが残っている~~ → 対応済み（2026-07-02）
- プレフィックス無しの `ndmf.json`（en/ja両方）を削除し、不足していたキー（`NDMF.DiffVertices`等）を正式な `en_ndmf.json`/`ja_ndmf.json` にマージ済み。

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
- 🔴 の2件（`.meta`未コミット、キャッシュのバグ）を含め、本ファイルの指摘は全て対応済み（2026-07-02）。
- 構造・設計に関する提案は [08_refactor_review.md](08_refactor_review.md) にまとめた（プラグイン探索の共通化は対応済み、複数アバターキャッシュは引き続き未対応）。
