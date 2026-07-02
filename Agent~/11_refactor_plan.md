# 全体レビュー・リファクタリング計画（2026-07-02）

今回のセッションで追加した機能（PhysBone/Contact/Constraint/Parameter/Performance Rank/AssetHealth/DuplicateMaterial/DownloadSize/DirtyCheck/複数アバターキャッシュ等）を対象に、コード全体を通しでレビューした結果と、優先順位付きのリファクタリング計画。

ローカライズキーの整合性（`Localization.Get`で参照している全80キーがen/ja両方に存在するか）は機械チェック済みで問題なし。

**2026-07-02 追記**: #1, #2, #3, #6, #7 は対応済み。#4, #5 はユーザー指示により対応不要と判断（現状のまま記録として残す）。

---

## 🔴 優先度High

### 1. ~~`DuplicateMaterialDrawer` がGUI再描画のたびにO(N²)の全プロパティ比較を行っている~~ → 対応済み
- [Editor/UI/Material/DuplicateMaterialDrawer.cs](Editor/UI/Material/DuplicateMaterialDrawer.cs)
- 他の統計は全て「Collectorで1回だけ計算 → Versionでキャッシュ」という設計だが、これだけ例外的に`OnGUI`内で`GroupEquivalentMaterials`を毎回実行している。
- マテリアル数が多いアバター（liltoon等で数十枚）だと、`AreEquivalent`（シェーダーの全プロパティを`GetColor`/`GetVector`/`GetFloat`/`GetTexture`等で舐める処理）がO(N²)回呼ばれる。IMGUIは再描画がかなり頻繁（マウスオーバー等でも走る）なため、体感できるカクつきになりうる。
- **対応**: `DuplicateMaterialAddonData`（[Editor/Core/DuplicateMaterialAddonData.cs](Editor/Core/DuplicateMaterialAddonData.cs)）を追加し、`ModelStatsEngine.Calculate`の中で`ApplyFinalModifiers`の後に`DetectDuplicateMaterials`を1回だけ実行するようにした（アバタールートのマージ済み`SharedMaterials`が必要なため、`IModelStatCollector`ではなくエンジン側のポスト処理として実装）。Drawerは計算結果を読むだけになった。副作用として、検出範囲が「選択サブツリー」から「アバター全体」に変わった（アニメーション/Modular Avatar経由の参照も含めて検出できるようになり、範囲としてはむしろ改善）。

---

## 🟡 優先度Medium

### 2. ~~VRC公式パフォーマンス計算(`AvatarPerformance.CalculatePerformanceStats`)が1回のキャッシュ再計算で複数回走る~~ → (a)を対応済み
- `DownloadSizeCollector`（[Editor/Collectors/DownloadSizeCollector.cs](Editor/Collectors/DownloadSizeCollector.cs)）は`ModelStatsEngine.Calculate`実行のたびにアバタールートで1回、`PerformanceRankUtility.Calculate`（＝VRC公式の全コンポーネントスキャン）を呼ぶ。
- `NdmfBuildHelper.ExecuteBuildAndCompare`（[Editor/Core/NdmfBuildHelper.cs](Editor/Core/NdmfBuildHelper.cs)）は内部で`ModelStatsEngine.Calculate(avatarRoot)`と`ModelStatsEngine.Calculate(processedAvatar)`を呼ぶ（＝それぞれの中でDownloadSizeCollector経由のVRC公式計算が1回ずつ走る）のに加えて、PC/Quest×Pre/Postの4回を明示的に追加で呼んでいる。
- 結果、「Build & Compare」を1回押すと`AvatarPerformance.CalculatePerformanceStats`が最大6回（うち2回はDownloadSizeCollector経由の重複）実行される。ボタン押下時のみなので致命的ではないが、無駄は無駄。
- 同様に`ParameterUsageCollector`（NDMFの`ParameterInfo.GetParametersForObject`、これも独自にアバター全体を再帰走査する）も、通常のヒエラルキー変更のたびに１回自動で走る。`ModelStatsEngine.OnHierarchyChanged`が全キャッシュを破棄する設計（[06_code_review.md](06_code_review.md)/[08_refactor_review.md](08_refactor_review.md)で意図的に選択した安全側の挙動）と組み合わさると、**アバターを表示しながら編集していると、VRC公式計算とNDMF ParameterInfo計算が階層変更のたびに毎回自動で再実行される**。複雑なアバターでは編集中の体感速度に影響しうる。
- **対応**: (a)を実施。`DownloadSizeAddonData`（[Editor/Core/DownloadSizeAddonData.cs](Editor/Core/DownloadSizeAddonData.cs)、`core`名前空間へ移動）にPC基準の`AvatarPerformanceStats`本体を保持させ、`NdmfBuildHelper`はまずそれを再利用し、無ければ（コンテナがルートの場合など）フォールバックで計算する形にした。1回のBuild & Compareあたりの公式計算呼び出しは6回→4回に削減（Quest分は元々キャッシュがないため据え置き）。
- (b)（遅延計算化）は一貫性が崩れる懸念があり見送り。必要になれば再検討。

### 3. ~~`MiscPerformanceCollector`のBoneCountは非公式な単純合算で、VRC公式Rankの`boneCount`と一致しない場合がある~~ → 注記を追加して対応済み
- [Editor/Collectors/MiscPerformanceCollector.cs:22](Editor/Collectors/MiscPerformanceCollector.cs#L22) `data.BoneCount += smr.bones?.Length ?? 0;`
- 複数のSkinnedMeshRendererが同じボーン（Armature）を共有している場合、単純合算だと同じボーンを複数回カウントする。一方、NDMFパネルに表示するVRC公式のPerformance Rank（[Editor/Core/PerformanceRankUtility.cs](Editor/Core/PerformanceRankUtility.cs)経由）の`boneCount`は重複排除された値になっている可能性が高い。
- 両方のパネルを見比べたユーザーが「ボーン数が違う」と混乱する可能性がある。
- **対応**: [Editor/UI/Performance/MiscPerformanceDrawer.cs](Editor/UI/Performance/MiscPerformanceDrawer.cs)のBoneCount行にツールチップを追加し、単純合算であること・公式Rankの値とは異なりうることを明記した。重複排除の実装（`HashSet<Transform>`化）は行っていない（`Merge`パターンから外れる特別扱いが必要になるため、必要になれば別途対応）。

---

## 🟢 優先度Low（対応不要と判断・現状のまま）

### 4. `RootCache`の複数アバターキャッシュに退避(eviction)ポリシーがない
- [Editor/Core/ModelStatsEngine.cs](Editor/Core/ModelStatsEngine.cs)の`_caches`は、ヒエラルキー変更が起きない限り増え続ける（１つのUnityセッション内で多数の異なるアバターを見て回った場合）。
- `OnHierarchyChanged`が全クリアするため実害は出にくいが、理論上は無制限に増える。**ユーザー指示により対応不要と判断**。将来的にメモリが問題になったら、LRUで直近N件だけ保持する等を検討。

### 5. `ConstraintCollector.HasConstraintAncestor`は全ノードでO(depth)の祖先探索を行う
- [Editor/Collectors/ConstraintCollector.cs:71-79](Editor/Collectors/ConstraintCollector.cs#L71-L79)
- ノード数×階層深さのオーダーになるが、Collector内（＝キャッシュ計算時のみ）の処理であり毎フレームではないため、実務上のアバターサイズでは問題にならない想定。**ユーザー指示により対応不要と判断**。[09_feature_spec_dynamics.md](09_feature_spec_dynamics.md)で最初から許容している設計判断でもある。

### 6. ~~`AssetHealthCollector`が共有アセットに対して`AssetDatabase`検索を重複して行う~~ → 対応済み
- [Editor/Collectors/AssetHealthCollector.cs](Editor/Collectors/AssetHealthCollector.cs)にMesh/Textureごとの静的キャッシュ（`MeshHealthCache`/`TextureHealthCache`）を追加し、同じアセットへの`AssetDatabase.GetAssetPath`/`AssetImporter.GetAtPath`呼び出しをアセットあたり1回に削減した。

### 7. ~~`ModelStatsUtility.GetTexturesFromMaterial`のシェーダープロパティ列挙は依然未キャッシュ~~ → 対応済み（#1と同時実施）
- `ModelStatsUtility.GetShaderProperties(Shader)`にシェーダーごとのプロパティ一覧キャッシュを追加し、`GetTexturesFromMaterial`・`GetTexturePropertyName`・新設の`MaterialEquivalence`（#1）の3箇所で共有するようにした。

---

## ✅ 良かった点（継続すべき設計）
- `IAddonData`パターンが今回の大量追加（PhysBone/Contact/Constraint/Perf/Health/Param/Size）で完全に実証された。コアエンジンに一切手を入れずに全部乗った。
- `PluginDiscovery`共通化のおかげで、新規Collector/Drawerの追加が「ファイルを置くだけ」で済むようになっている。
- ローカライズのファイル分割規約（機能ごとに`xx_foo.json`）が徹底されており、キー漏れが機械チェックで0件だった。
- 複数アバターキャッシュ化（`Dictionary<int, RootCache>`）により、[06_code_review.md](06_code_review.md) #2のバグと[08_refactor_review.md](08_refactor_review.md) #1の設計課題が同時に解消された。
