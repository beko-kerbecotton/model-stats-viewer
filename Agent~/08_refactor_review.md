# リファクタ・設計レビュー

`06_code_review.md` がバグ寄りの指摘なのに対し、こちらは PhysBone/Contact/Constraint/Animationパラメータ等の新機能を追加していく上での構造的な提案をまとめる。

---

## 1. `RootCache` が1アバター分しか保持できない
- [Editor/Core/ModelStatsEngine.cs](Editor/Core/ModelStatsEngine.cs) の `_cache` は単一の `RootCache` フィールド（複数形ではない）。選択中のアバタールートが変わるたびに丸ごと再計算される。
- `06_code_review.md` #2（キャッシュ命中判定が名前比較）とあわせて、`_cache` を `Dictionary<int /*rootInstanceId*/, RootCache>` にし、キーを `GetInstanceID()` にすることを推奨。
  - 複数アバターを行き来しながら比較する使い方（今回の要望にある「反応するPhysBoneColliderへ飛ぶ」機能で別アバラーのコライダーを参照する場合など）でも再計算コストが減る。
  - `OnHierarchyChanged`/`OnSceneOpened` での全クリアはそのまま維持でよい（ライフサイクル管理は現状の実装で問題ない）。

## 2. リフレクションによる「プラグイン探索」が3箇所でほぼ同じコードになっている
- `ModelStatsEngine.Initialize()`（`IModelStatCollector`/`IStatModifier` 探索）
- `ResourceDrawerRegistry.Initialize()`（`IResourceDrawer` 探索）
- `ModelStatsInspectorGUI.InitializeDrawers()`（`IModelStatsDrawer` 探索）
- いずれも `AppDomain.CurrentDomain.GetAssemblies().SelectMany(GetTypes()).Where(assignable).Select(Activator.CreateInstance)...OrderBy(Priority)` という同一パターン。
- PhysBone/Contact/Constraint 対応で Collector・Drawer が増えるたびにこのパターンが増殖するので、`internal static class PluginDiscovery { public static List<T> FindAll<T>() where T : class }` のような小さな共通ヘルパーに切り出すことを推奨。挙動は変えず単純な重複除去なので、他タスクと独立して低リスクで着手できる。

## 3. `IAddonData` は新機能をそのまま乗せられる設計になっている（既存の良い設計の再確認）
- `NodeStats.GetAddonData<T>()` / `SetAddonData<T>()` / `Merge()` の仕組みは、Material/Textureのような「グローバルに共有されるHashSet」に載らない **ノード単位の集計値**（PhysBoneコンポーネント数、影響下ボーン数、Contact送受信リストなど）を保持するためにまさに使える形になっている。
- 新機能（PhysBone/Contact/Constraint/Animationパラメータ）は、
  1. `IAddonData` 実装クラスを1つ作る（カウンタ＋リストを保持、`Merge`で加算/合算）
  2. 対応する `IModelStatCollector` を `Editor/Collectors/` に追加（VRC SDKの型は `com.vrchat.avatars` が必須依存のため `#if` 不要）
  3. 表示用に `IModelStatsDrawer`（セクション）と必要なら `IResourceDrawer`（一覧アイテム、Material/Textureと同様のクリックジャンプ機能が欲しい場合）を追加
  という既存パターンに素直に乗せられる。コアエンジン（`ModelStatsEngine`/`NodeStats`/`RootCache`）に変更を入れる必要はない。

## 4. ローカライズのファイル分割規約を新機能でも踏襲する
- 既存は機能ごとに `xx.json` / `xx_material.json` / `xx_texture.json` / `xx_ndmf.json` に分割されている。
- 新機能追加時は `xx_physbone.json` / `xx_contact.json` / `xx_constraint.json` / `xx_parameter.json` のように追加し、メインの `xx.json` に混ぜないほうが今後の見通しがよい（`06_code_review.md` #5 で指摘した重複ファイル問題の再発防止にもなる＝ファイルを追加するときは必ず `xx_` プレフィックスを付ける、というルールを徹底する）。

## 5. `Editor/Addons/` と `Editor/Collectors/` の使い分け基準を明文化する
- 現状、`ModularAvatarCollector` は `Editor/Addons/ModularAvatar/` に置かれ `#if HAS_MODULAR_AVATAR` で守られている。一方 `MeshCollector`/`AnimationCollector`/`TextureAnalyzer` は `Editor/Collectors/` 直下で `#if` なし。
- 使い分けの実態は「`package.json` の `dependencies` に入っている＝必須依存（VRChat SDK、NDMFなど）は `Collectors/` 直下、任意依存（Modular Avatar、将来のLAC等）は `Addons/<PluginName>/` 配下＋バージョン定義の `#if`」という基準になっている。
- これは合理的だが `02_Archtecture.md` のフォルダ構成節には明文化されていないので、一文追記しておくと、今後 PhysBone/Contact/Constraint（VRC SDK＝必須依存）を `Collectors/` に置く、という判断が誰でも迷わずできる。
