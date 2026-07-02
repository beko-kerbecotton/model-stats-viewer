## フォルダ構成
本ツールはUnity Package Manager（UPM）に対応したパッケージ形式として開発するため、Unity上の配置パスは以下とする。
`Packages/net.bekobeko.modelstatsviewer/`

パッケージ配下に以下のサブフォルダを設けて処理を分離する(適宜追加すること)。
- `Editor/` (エディタ拡張コード)
  - `Core/` (走査エンジン、キャッシュ、コレクター等のロジック層)
  - `UI/` (EditorWindow、CustomEditor等の描画・インタラクション層)
- `Runtime/` (必要に応じてコンポーネント等)

## 禁止事項
- `workspace` 内の `Avatars/` フォルダ、およびVRChatアバターのアップロード用一時キャッシュ領域への直接の「手動書き込み・永続ファイルの生成」は全面禁止（すべてメモリ上、または一時オブジェクトとして処理すること）。

## 名前空間
ルート名前空間は以下とする。
`net.bekobeko.modeltatsviewer`

## コンポーネント設計（関心の分離）
UIを表示するクラスがデータやキャッシュの保持、および重い解析処理（リフレクションや全探索）を行わないように徹底して分離すること。
- **UI層（Inspector/Window）**: 表示のプロフェッショナルとして、Engineから渡されたデータ（Version）の監視と描画のみを担当する。
- **データ・ロジック層（Engine/Cache）**: ツリー構築、リフレクションによる型解析、ハッシュ計算、キャッシュの管理を担当する。

### Collector/Addonの配置基準
- VRC SDK（`com.vrchat.avatars`）やNDMF（`nadena.dev.ndmf`）など`package.json`の必須依存に属する型（`VRCPhysBone`、`VRCContactSender`、各種Constraint等）を扱うCollectorは `Editor/Collectors/` 直下に `#if` なしで置く。
- Modular Avatar等、任意インストールの外部パッケージに依存するCollectorは `Editor/Addons/<PluginName>/` に置き、`versionDefines` で定義したシンボル（`HAS_MODULAR_AVATAR`等）で `#if` ガードする。
- ノード単位で集計しきれない値（コンポーネント数、参照リストなど）は `IAddonData` を実装したクラスに持たせ、`NodeStats.GetAddonData<T>()` 経由でCollector/Drawer間を受け渡す。

## 実装状況（2026-07-02時点）

### ✅ 実装済み
- Hierarchyの全探索木構造（`NodeStats`）の構築、`VRCAvatarDescriptor` によるアバタールートの動的特定
- `RootCache` のVersion管理によるキャッシュ機構。`Dictionary<int, RootCache>`でアバタールート(シーン階層上の物理ルート)のInstanceIDごとに独立してキャッシュを保持し、複数アバターを行き来しても再計算されない
- 頂点数・ポリゴン数・VRAM使用量・マテリアル一覧・テクスチャ一覧（使用元へのクロスリファレンス付き）
- 既知コンポーネント専用の`IModelStatCollector`群（Mesh/Animation/ModularAvatar/PhysBone/Contact/Constraint/その他Performance Rank項目/アセットヘルス/Expression Parameter使用量/ダウンロードサイズ）
- PhysBone / PhysBoneColliderの集計とコライダーへのジャンプ表示（Material/Textureドロワーを再利用）
- Contact Sender/Receiverの集計と、同一アバター内でのタグ一致候補表示
- Constraint（VRC公式・Unity純正の両方）の集計と、祖先方向のConstraint検知警告
- NDMF `ParameterInfo` APIを用いたExpression Parameterのbit使用量表示（Modular Avatar/lilycalInventory等サードパーティの申告値も自動的に含む）
- NDMFビルド前後の統計比較（`NdmfBuildHelper`）、およびVRChat公式`AvatarPerformance.CalculatePerformanceStats`によるPerformance Rank表示（PC/Quest切替、ビルド前後比較）
- 軽量なDirtyチェック（構造指紋によるビルド後の変更検知。値のみの変更は非対応）
- 重複マテリアルインスタンスの検出、アセットのインポート設定警告（Read/Write、Mipmap Streaming、BlendShape Normals、Missing Script、Missing Material Slot、Missing Shader）
- 日本語/英語のローカライゼーション（機能ごとにファイル分割）

### 📅 未実装・既知のギャップ
- 未知コンポーネントに対する汎用リフレクション走査（`GenericReflectionCollector`相当）。現状は既知コンポーネント専用の走査のみ
- 複数アバター混在時の警告表示、TreeViewによる可視化拡張
- Expression Menu ↔ Parameter の相互参照表示
- Expression Menu ↔ Parameter の相互参照表示
- 「未使用マテリアル/テクスチャ」の検出: 検討の結果、現在のアーキテクチャでは意味のある形で実装できないと判断した（`SharedMaterials`/`SharedTextures` に追加される際は必ず`ResourceInventory`への登録とセットで行われるため、「登録されているが参照ゼロ」というケースがそもそも発生しない。プロジェクトのアセットフォルダ全体をスキャンする「本当に未使用なアセット」の検出は、Hierarchy走査ベースの本ツールの設計とは別軸の機能になるため対象外とした）