# リファクタ・設計レビュー

`06_code_review.md` がバグ寄りの指摘なのに対し、こちらは PhysBone/Contact/Constraint/Animationパラメータ等の新機能を追加していく上での構造的な提案をまとめる。

---

## 1. `RootCache` が1アバター分しか保持できない（未対応・残課題）
- [Editor/Core/ModelStatsEngine.cs](Editor/Core/ModelStatsEngine.cs) の `_cache` は単一の `RootCache` フィールド（複数形ではない）。選択中のアバタールートが変わるたびに丸ごと再計算される。
- `06_code_review.md` #2（キャッシュ命中判定が名前比較）とあわせて、`_cache` を `Dictionary<int /*rootInstanceId*/, RootCache>` にし、キーを `GetInstanceID()` にすることを推奨。
  - 複数アバターを行き来しながら比較する使い方（今回の要望にある「反応するPhysBoneColliderへ飛ぶ」機能で別アバラーのコライダーを参照する場合など）でも再計算コストが減る。
  - `OnHierarchyChanged`/`OnSceneOpened` での全クリアはそのまま維持でよい（ライフサイクル管理は現状の実装で問題ない）。

## 2. ~~リフレクションによる「プラグイン探索」が3箇所でほぼ同じコードになっている~~ → 対応済み（2026-07-02）
- [Editor/Core/PluginDiscovery.cs](Editor/Core/PluginDiscovery.cs) に `FindTypes<T>()`/`FindAndCreate<T>()` を切り出し、`ModelStatsEngine`/`ResourceDrawerRegistry`/`ModelStatsInspectorGUI` の3箇所から利用する形に統一済み。挙動は変えていない。

## 3. `IAddonData` は新機能をそのまま乗せられる設計になっている → 実証済み
- `NodeStats.GetAddonData<T>()` / `SetAddonData<T>()` / `Merge()` の仕組みが想定どおり機能し、PhysBone/Contact/Constraint/その他Performance Rank項目/アセットヘルス/Expression Parameter使用量/ダウンロードサイズの全てがコアエンジン（`ModelStatsEngine`/`NodeStats`/`RootCache`）に変更を入れずに追加できた（Constraintの祖先検知のみ、ノード固有データを`IAddonData`内に持たせつつ`Merge`で意図的に合算しない、という応用パターンを使っている）。

## 4. ~~ローカライズのファイル分割規約を新機能でも踏襲する~~ → 踏襲済み
- PhysBone/Contact/Constraint/その他Performance Rank項目/アセットヘルス/Expression Parameter/重複マテリアル/サイズ表示、いずれも `xx_物理ボーン名.json` 形式（`xx_physbone.json`/`xx_contact.json`/`xx_constraint.json`/`xx_perf.json`/`xx_health.json`/`xx_param.json`/`xx_dupmat.json`/`xx_size.json`）で追加し、メインの `xx.json` には混ぜていない。

## 5. ~~`Editor/Addons/` と `Editor/Collectors/` の使い分け基準を明文化する~~ → 対応済み
- `02_Archtecture.md` の「Collector/Addonの配置基準」節に明文化した。今回追加したPhysBone/Contact/Constraint/その他Performance Rank項目/アセットヘルス系のCollectorは全てVRC SDK（必須依存）のみに依存するため `Editor/Collectors/` 直下に配置した。
