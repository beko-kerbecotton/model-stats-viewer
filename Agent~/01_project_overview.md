# Model Stats Viewer

VRChatのアバター改変・最適化を行うユーザーおよび研究者向けに、アバターの構成要素（ポリゴン数、マテリアル、テクスチャ等）を階層構造のまま可視化・分析するUnity Editor拡張を作成する。

## UI/UX（ユーザーインターフェース）方針
コンセプト: Unity公式のインスペクターやHierarcyに馴染むデザインを意識し、複雑な木構造データを直感的に一覧できるUIを目指す。

操作の入口（エントリーポイント）:
- カスタムInspector GUI: 特定のゲームオブジェクトやコンポーネントを選択した際、それが属する「アバタールート」を自動特定し、そのコンポーネント単体ではなく「アバター全体におけるその要素の負荷」を即座に表示する。

## 解析の基本ロジック（木構造ベースの全探索）
- Hierarchy上のゲームオブジェクトを最上位から再帰的に走査し、`NodeStats` による木構造を構築する。
- `VRCAvatarDescriptor` コンポーネントがアタッチされている GameObject を自動的に「アバタールート（統計の頂点）」としてマーキングする。
- アバタールートより上の階層（例: 複数のアバターをまとめる空の GameObject）は単なるコンテナとして扱い、配下のアバター統計を分離・統合して処理する。

## ハイブリッド型コンポーネント走査（未知コンポーネント対応）
- 既知のコンポーネント（`Renderer`、`VRCPhysBone`、`VRCContactSender`/`Receiver`、Constraint類 等）は専用の高速ロジック（`MeshCollector`/`PhysBoneCollector`等の各`IModelStatCollector`実装）で処理する。
- 未知のコンポーネントに遭遇した場合、リフレクションを用いて内部フィールドを再帰的に走査し、隠れたテクスチャ参照などを自動抽出する構想があるが、**この汎用リフレクション走査（`GenericReflectionCollector`相当）は現時点では未実装**。既知コンポーネント専用の走査のみに対応しているため、未対応のコンポーネント/ScriptableObject内のテクスチャ参照は拾えない（詳細: `06_code_review.md`）。

## NDMF/VRCFury連携と非破壊改変のDirtyチェック
- エディタ上の原始的な状態（ビルド前）だけでなく、NDMF（Non-Destructive Modular Framework）のビルド処理を内部で擬似的に呼び出し、VRCFuryやModular Avatarが改変を適用した「最終出力状態（ビルド後）」の統計を取得・比較する。（実装済み: `NdmfBuildHelper`。あわせてVRChat公式の`AvatarPerformance.CalculatePerformanceStats`によるPerformance Rank判定もビルド前後・PC/Quest別に表示する）
- ビルド後の統計を保持したまま、ユーザーがエディタ上でさらに改変を加えた場合、オブジェクトのコンポーネント構成や参照から抽出した「ハッシュ（指紋）」を比較し、Gitのように変更（Dirty状態）を検知してUI上で再ビルドを促す。
  - 軽量版を実装済み（`DirtyCheckUtility`）: GameObjectの有効状態・コンポーネント型構成・階層構造からハッシュを計算し、ビルド時点と現在で差があれば警告を出す。
  - ただし既存コンポーネントの**値だけの変更**（例: PhysBoneのstiffnessを変更しただけ等）までは検知できない軽量版であることに注意。フル版（全フィールド値まで見るハッシュ）が必要になった場合は別途検討する。