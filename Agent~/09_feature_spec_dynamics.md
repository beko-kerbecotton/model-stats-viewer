# 新機能仕様: PhysBone / Animationパラメータ / Constraint / Contacts / その他Performance Rank項目

`04_current_task.md` の #14〜#18 に対応する技術仕様。実装は [08_refactor_review.md](08_refactor_review.md) #3 の方針どおり、`IAddonData` + `IModelStatCollector` + `IModelStatsDrawer`/`IResourceDrawer` の既存パターンに乗せる。VRC SDK (`com.vrchat.avatars`/`com.vrchat.base`) は `package.json` の必須依存なので、新規Collectorは `Editor/Collectors/` 直下に `#if` なしで置ける（[08_refactor_review.md](08_refactor_review.md) #5）。

API情報は `E:/VRChatProjects/AvatarTest` にインストール済みの VRChat SDK / Avatar Optimizer / Modular Avatar のソース・DLLを実際に調査して確認したもの。ただし一部（`VRCConstraintSourceKeyableList`の内部構造、MA param-introspectionの正確なクラス名）はDLLコンパイル済みで完全な行番号までは追えていないため、実装着手時に該当DLLをデコンパイル/`ILSpy`等で最終確認すること。

---

## 14. PhysBone / PhysBoneCollider の表示

### 対象コンポーネント
- `VRC.SDK3.Dynamics.PhysBone.Components.VRCPhysBone`（基底 `VRC.Dynamics.VRCPhysBoneBase`）
- `VRC.SDK3.Dynamics.PhysBone.Components.VRCPhysBoneCollider`（基底 `VRC.Dynamics.VRCPhysBoneColliderBase`）
- 両者は完全に独立した `MonoBehaviour`（PhysBoneの子コンポーネントではない）。同じGameObjectに乗る必要もない。

### 主要フィールド
- `VRCPhysBoneBase.colliders : List<VRCPhysBoneColliderBase>` — 直接参照。タグ/グループによる間接参照方式は存在しない。
- `VRCPhysBoneBase.rootTransform : Transform` — ボーンチェーンの起点（nullなら自分のTransform）。
- `VRCPhysBoneBase.ignoreTransforms : List<Transform>` — チェーンから除外する子。
- `VRCPhysBoneBase.multiChildType` (enum) / `endpointPosition : Vector3` — 分岐ボーンの扱い。
- `VRCPhysBoneColliderBase.shapeType` (enum: `Sphere`/`Capsule`/`Plane`), `radius`, `height`, `position`, `rotation`, `rootTransform`。

### 表示方針
- **配下集計（アバター全体表記と同じ形式）**: 現状の頂点数等と同様に「選択ノード配下のPhysBone数 / アバター全体のPhysBone数」を出す。カウント対象は VRC公式パフォーマンスランクに合わせて次の2種類を**両方**出す（`AvatarPerformanceStats.physBone.componentCount` と `physBone.transformCount` に対応）:
  - **PhysBoneコンポーネント数**（`componentCount`）— これが実際にVRC公式のPerformance Rank判定で使われる数値。1つのPhysBoneコンポーネントが何本ボーンを揺らしていても「1」としてカウントされる仕様のため、Rank表示（#1のバッジ機能）はこちらを使う。
  - PhysBoneが実際に影響するTransform数（`transformCount`。`rootTransform`からチェーンを辿った本数の合計、`ignoreTransforms`で除外された分は数えない）— Rank判定には直接使われないが「1個のPhysBoneで100本のボーンを揺らしている」という実質負荷を把握するための補助指標として両方出す。
  - PhysBoneColliderコンポーネント数
- **反応するColliderへジャンプする機能**: PhysBoneの詳細を開いたときに `colliders` リストの各要素を `EditorGUILayout.ObjectField` で並べる（Material一覧と同じ見た目）。ObjectFieldは標準でクリック→Hierarchyでハイライト/選択が効くため、追加のPing処理を書かなくても「見て飛ぶ」要件は満たせる。
  - さらに、そのCollider(のGameObject)にRendererが付いている場合は、既存の `ModelStatsEngine.GetCurrentStats(colliderGameObject)` から `SharedMaterials`/`SharedTextures` を取得して、`MaterialItemDrawer`/`TextureItemDrawer` を**再利用**して小さく展開表示する（＝「マテリアルから参照テクスチャが見えるように」を、既存Drawerの使い回しで実現する）。同一アバター内であれば `RootCache.NodeMap` に全ノードの統計が入っているのでこのルックアップはそのまま動く。

### IAddonData設計案
```csharp
class PhysBoneAddonData : IAddonData {
    int ComponentCount;
    int AffectedTransformCount;
    int ColliderComponentCount;
    List<(VRCPhysBone bone, List<VRCPhysBoneColliderBase> colliders)> OwnBones; // ジャンプ表示用（マージ時は空リストのまま、自ノード分のみ保持でよい）
}
```
※ ジャンプ表示に使う「どのPhysBoneがどのColliderを持つか」は集計値ではないので、`ResourceInventory`と同様に「Colliderオブジェクト→それを使っているPhysBoneのコンテキスト」という逆引きを`Inventory`に登録する形でも良い（Material/Textureの仕組みとの一貫性が高い）。

---

## 15. Animationパラメータ数の表示

### 前提知識（重要）
VRChatのExpression Parametersは **256bit** の予算制で、`bool`=1bit、`int`/`float`=8bit として消費される。ユーザーが手で置いた `VRCExpressionParameters` アセットの中身だけを見ても、Modular AvatarやlilycalInventoryがビルド時に動的追加するパラメータは反映されない。したがって「パラメータ数」は**個数だけでなくbit消費量**も併記するのが実用的（256bitに対して何bit使っているか）。

### 対応方針（今回はMAのみでよい、との指示）
- Modular Avatarには `nadena.dev.modular-avatar.param-introspection` という**専用の別アセンブリ**が存在し、フルNDMFビルドを走らせなくても「最終的に生成される見込みのパラメータ一覧」を取得できるプロバイダ機構を持っている（lilycalInventory側もこの仕組みに登録して自身の動的パラメータを申告している——これが「MAのパラメータ数確認機能でlilycalInventoryも見えた」の正体で、lilycalInventoryが独自実装ではなくMAの`param-introspection`にプラグインとして相乗りしているため）。
- 実装時の注意: 正確なクラス名・メソッドシグネチャはDLL側にありこの調査では完全確定できなかった。着手時に `E:/VRChatProjects/AvatarTest/Packages/nadena.dev.modular-avatar/` 配下で asmdef名が `nadena.dev.modular-avatar.param-introspection` のフォルダを直接開いて公開APIを確認すること。
- **`#if HAS_MODULAR_AVATAR` の中でのみ有効化**し、MA未導入環境では「手打ちの `VRCExpressionParameters` のみ集計」にフォールバックする（現状の `ModularAvatarCollector` と同じ構え方: `Editor/Addons/ModularAvatar/` に追加）。

### 表示方針
- アバタールートのみで意味を持つ集計なので、`MainStatsDrawer` 的な「アバター全体サマリー」セクションに合計値（`パラメータ: 18個 / 132bit (256bit中)`）を1行出す。
- **個別パラメータも一覧表示する**（ユーザー要望）: Material/Texture一覧と同じ「折りたたみセクション＋アイテムDrawer」パターンで、パラメータごとに `名前 / 型 / bitコスト / 提供元（手動・MA・lilycalInventory等のバッジ）` を並べる。「このギミックが100bitも食っている」に気づけることが目的なので、bitコストの大きい順にソートしておくと実用的。

---

## 補足: PhysBone/Contact/Constraintの動的検出範囲について（reflection/animation解析）
- 理想は「特定のフレームでしかアクティブにならないPhysBone/Particle等」もAnimationのオブジェクト参照/Enabledカーブまで解析して拾うことだが、これは`AnimationCollector`の対象を大幅に広げる重い処理になる。
- 指示のとおり、**まずは静的な構成（シーン上に存在するコンポーネントそのもの）のカウントのみを実装**し、Animationカーブ経由での有効/無効解析は将来的な拡張候補として保留する（実装しない場合も明確にコメントで残す）。

---

## 16. Constraintの表示

### 対象コンポーネント
VRChatは統一Enumではなく**型ごとに別クラス**（`VRC.SDK3.Dynamics.Constraint.Components` 名前空間）:
`VRCParentConstraint` / `VRCPositionConstraint` / `VRCRotationConstraint` / `VRCScaleConstraint` / `VRCAimConstraint` / `VRCLookAtConstraint`。
全て共通基底 `VRC.Dynamics.VRCConstraintBase`（`IsActive`, `GlobalWeight`, `Locked`, `Sources`）を持つ。`Sources`の各要素は `SourceTransform`(Transform) と `Weight`(float) を持つ。

さらに、Unity純正の `UnityEngine.Animations.IConstraint`（`ParentConstraint`/`PositionConstraint`/`RotationConstraint`/`ScaleConstraint`/`AimConstraint`/`LookAtConstraint`）も、VRChat SDKがビルド時に自動でVRC版へ変換するため、**アバター制作では両方が使われうる**。検出は `is VRCConstraintBase` と `is IConstraint` の両方をチェックする必要がある（Avatar Optimizer側のコードも両方チェックしている＝実務上必須の対応）。

### 表示方針
- 通常のCollector同様、GameObjectにConstraintが付いていれば「Sourcesに指定されているTransform一覧」をObjectFieldで表示（PhysBoneのColliderジャンプと同じ考え方でクリックして飛べる）。
- **要望の「親オブジェクト側にConstraint/参照が付いている場合の警告」**: これは子孫方向ではなく**祖先方向**を見る必要がある点で他の統計と性質が違う。具体的には「選択中のオブジェクトの**親またはその上位**が何らかのConstraintの`Sources`（動かされる側=Constraint自体を持つオブジェクト）である場合、そのオブジェクトの位置は他のオブジェクトに追従して動くため、配下オブジェクトの手動位置合わせが無意味になる」という警告。
  - 実装は「Constraintを持つ祖先を探す」のではなく、**「自分の祖先のうち、いずれかにConstraintコンポーネントが付いているか」を`FindAvatarRoot`と同様に親を辿って判定する**シンプルなロジックで足りる（Constraintを`Sources`側から逆引きする必要はない。Constraintコンポーネントが付いているGameObject自体が「他に追従して動くGameObject」なので、その配下は全て影響を受ける）。
  - `ModelStatsEngine.TraverseAndCollect`で`IsEditorOnly`を親から子へ伝播させているのと全く同じパターンで、`bool hasConstraintAncestor`を親から子へ伝播させて`NodeStats`に持たせれば良い（新規の走査ロジック追加は不要、既存の伝播機構に1項目足すだけ）。
- UI: 警告アイコン + ツールチップで「祖先の●●にConstraintが付いています。配下の位置調整はビルド後の実際の位置と一致しない可能性があります」のように表示し、クリックでConstraintの付いている祖先へPing。

---

## 17. Contactsの表示

### 対象コンポーネント
`VRC.SDK3.Dynamics.Contact.Components.VRCContactSender` / `VRCContactReceiver`（共通基底 `ContactBase`）。

### 主要フィールド
- 共通: `collisionTags : List<string>`, `radius : float`, `rootTransform : Transform`
- Receiver: `parameter : string`（駆動するAnimatorパラメータ名）, `receiverType`(enum: `Constant`/`OnEnter`/`Proximity` — Constant/OnEnterはbool、Proximityはfloatパラメータに対応)
- **訂正（2026-07-02）**: 当初 Sender に `allowSelf : bool` があると記載していたが、実装時にコンパイルエラーで判明した誤り。`allowSelf` は **PhysBoneの`CollisionFilter`（`collisionFilter`/`grabFilter`/`poseFilter`）が持つフィールドであり、Contactsには存在しない**。Contactsの自己反応可否を制御する専用フィールドはSDK上に見当たらないため、静的解析ではタグ一致のみで候補を出す（自アバター内は常にマッチ候補として扱う）。

### マッチング仕様の注意
SDK内にマッチング処理の実装は無く（クライアント側クローズドソース）、**タグの文字列一致**で判定されることだけがドキュメント/フィールド構成から読み取れる仕様。「どれに反応するか」は静的解析ではタグの集合演算（アバター内の全SenderのcollisionTags ∩ 該当ReceiverのcollisionTags）で**候補**を出すところまでが限界。ワールド側のギミックとのマッチングは原理的に検出不可能（ワールド側のコードは見えないため）。

### 表示方針
- Sender/Receiverそれぞれの `collisionTags` をバッジ表示。
- Receiverについては、**同一アバター内**でタグが1つでも一致するSenderの一覧を「反応候補」として列挙する（`ResourceInventory`と同様、タグ文字列をキーにした逆引きテーブルを`RootCache`の計算時に1回作っておくと効率的: `Dictionary<string /*tag*/, List<VRCContactSender>>`）。
- ワールド側ギミックとのマッチは対象外である旨をヘルプテキストで明記する（過信させない）。

---

## 18. その他 VRChat Performance Rank 項目（カウントのみ）

VRChat公式SDK (`SDKPerformanceDisplay.cs` / `AvatarPerformanceStats`) で実際に参照されているカテゴリを確認した。既存実装でカバー済みのもの（PolyCount, MaterialCount, TextureMegabytes相当のVRAM）を除き、残りは以下（カウントのみでよい、との指示どおりまずは配下合計/全体合計の数値だけ出す）:

| カテゴリ | フィールド名 | 備考 |
|---|---|---|
| SkinnedMeshRenderer数 | `skinnedMeshCount` | |
| MeshRenderer数 | `meshCount` | |
| Animator数 | `animatorCount` | |
| Bone数 | `boneCount` | SkinnedMeshRendererの`bones`配列由来 |
| Light数 | `lightCount` | ユーザー要望に明示あり |
| ParticleSystem数 | `particleSystemCount` | |
| Particle最大同時発生数 | `particleTotalCount` | |
| Particle最大メッシュポリゴン数 | `particleMaxMeshPolyCount` | |
| ParticleでTrails使用 | `particleTrailsEnabled` | bool（使用有無） |
| ParticleでCollision使用 | `particleCollisionEnabled` | bool（使用有無） |
| TrailRenderer数 | `trailRendererCount` | |
| LineRenderer数 | `lineRendererCount` | |
| Raycast数 | `raycastCount` | 現状どのコンポーネントが該当するか要調査（VRC公式ドキュメント上はPhysicsRaycaster等） |
| Cloth数 | `clothCount` | |
| Cloth最大頂点数 | `clothMaxVertices` | |
| PhysicsCollider数 | `physicsColliderCount` | PhysBoneColliderとは別（Unity標準の`Collider`） |
| PhysicsRigidbody数 | `physicsRigidbodyCount` | |
| AudioSource数 | `audioSourceCount` | |
| （参考）ConstraintDepth | `constraintDepth` | #16と合わせて実装するなら深さ（Constraintの入れ子段数）も出せると尚良い |

実装はほぼ全て `GetComponentsInChildren<T>()` を使ったシンプルなCollector（既存`MeshCollector`と同構造）で足りる。1つの `MiscPerformanceCollector : IModelStatCollector` にまとめて、`IAddonData`側に上記フィールドをそのままint/boolで持たせるのが簡潔。

---

## 19. アセットヘルスチェック（警告表示）
[10_feature_suggestions.md](10_feature_suggestions.md) の指摘を踏まえた警告項目。既存の `TextureItemDrawer`/`MeshCollector` が対象アセットに既にアクセスしているので、そこに警告バッジを追加する形で実装する。

- **メッシュ Read/Write が無効** → 警告。NDMF/Avatar Optimizer等の非破壊改変ツールはビルド時にメッシュを読み書きするため、**編集中はRead/Write有効を推奨**（旧来の「R/Wはメモリを食うからOFF推奨」という単純な話ではなく、非破壊ワークフロー前提だと逆にONが正しい。最終ビルド後にAAO等が自動でOFFへ落とすので手動での事前OFFは不要かつ有害）。`Mesh.isReadable == false` を検出したら警告。
- **テクスチャ Read/Write が有効** → 警告。**メッシュとは逆で、テクスチャはRead/Write無効が正**（有効にするとCPU側にも複製を保持し余分にメモリを消費するため）。`TextureImporter.isReadable == true` を検出したら警告する（実装当初はメッシュと同じ理由でON推奨と誤って書いていたが、これは誤り。2026-07-02訂正）。
- **Mipmap Streamingが無効** → 警告。VRAM使用量最適化の観点で有効化が推奨されるため、`TextureImporter.mipmapEnabled && !streamingMipmaps` のようなケースで警告。
- **BlendShape Normals が「Calculate」になっている** → 警告。表情等のBlendShapeで法線再計算(Calculate)を使うと、ビルド時間増加や意図しないシェーディング崩れの原因になりやすい。`ModelImporter.importNormals`ではなく`ModelImporter`のBlendShape法線モード（`ModelImporter.normalCalculationMode`相当、詳細はインポーター設定要確認）をチェックし、Calculateなら警告。

いずれも「警告があるかどうか」を`NodeStats`の配下集計に載せ（EditorOnly伝播と同様の仕組みでも、単純に`HashSet<Object>`に問題アセットを集めるだけでも良い）、Material/Texture一覧の項目に警告アイコンを添える形で表示する。

## 20. NDMFビルド差分パネルへのPerformance Rank表示
[10_feature_suggestions.md](10_feature_suggestions.md) #1（VRC公式パフォーマンスランクのバッジ表示）は、**`BuildDiffDrawer`（NDMFビルド前後比較パネル）内に統合する**のが最も筋が良い。理由:
- VRChatの実際のPerformance Rank判定は、NDMF/AAO等による最終ビルド後の状態に対して行われるものなので、「NDMFビルド後の統計＝事実上のPerformance Rank測定用データ」として扱える。
- 現状 `NdmfBuildHelper.ExecuteBuildAndCompare` は Pre/Post の Vertices/Triangles/Vram/MaterialCount/TextureCount しか比較していない（[Editor/Core/BuildDiffData.cs](Editor/Core/BuildDiffData.cs)）。ここに本タスクで追加する全カテゴリ（PhysBone/Contact/Constraint/その他カウント）のPre/Post値を足し、それぞれに公式ランクの色バッジを付ける。
- 通常のインスペクタ表示（ビルド前・編集中）側にも参考値としてランクを出しても良いが、「非破壊改変ツールが未適用の状態のランクは実際とズレる」ことをヘルプテキストで明示すること。

## 実装順序の提案
1. `08_refactor_review.md` #1（キャッシュのInstanceID化）を先に直す — PhysBone/Constraintのジャンプ機能でノード間参照が増えるため、キャッシュバグを先に潰しておいた方が安全。
2. #18（その他カウント）→ 最もシンプルで既存パターンの練習になる。
3. #19（アセットヘルスチェック）→ 既存Collectorへの追記で済み、独立性が高い。
4. #14 PhysBone → ジャンプ機能を含むUIパターンを確立。
5. #17 Contacts → タグ逆引きの仕組みを追加。
6. #16 Constraint → 祖先伝播ロジックを追加。
7. #20（NDMFパネルへのPerformance Rankバッジ統合）→ #14/#16/#17/#18のPre/Post値が揃ってから。
8. #15 Animationパラメータ → MA param-introspection APIの事前確認が必要なため最後。
