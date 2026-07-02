# 全体レビュー・リファクタリング計画（2026-07-02）

今回のセッションで追加した機能（PhysBone/Contact/Constraint/Parameter/Performance Rank/AssetHealth/DuplicateMaterial/DownloadSize/DirtyCheck/複数アバターキャッシュ等）を対象に、コード全体を通しでレビューした結果と、優先順位付きのリファクタリング計画。

ローカライズキーの整合性（`Localization.Get`で参照している全80キーがen/ja両方に存在するか）は機械チェック済みで問題なし。

---

## 🔴 優先度High

### 1. `DuplicateMaterialDrawer` がGUI再描画のたびにO(N²)の全プロパティ比較を行っている
- [Editor/UI/Material/DuplicateMaterialDrawer.cs](Editor/UI/Material/DuplicateMaterialDrawer.cs)
- 他の統計は全て「Collectorで1回だけ計算 → Versionでキャッシュ」という設計だが、これだけ例外的に`OnGUI`内で`GroupEquivalentMaterials`を毎回実行している。
- マテリアル数が多いアバター（liltoon等で数十枚）だと、`AreEquivalent`（シェーダーの全プロパティを`GetColor`/`GetVector`/`GetFloat`/`GetTexture`等で舐める処理）がO(N²)回呼ばれる。IMGUIは再描画がかなり頻繁（マウスオーバー等でも走る）なため、体感できるカクつきになりうる。
- **対応案**: 他の新機能と同じパターン（`IAddonData` + `IModelStatCollector`）に載せ替える。`DuplicateMaterialAddonData`（`List<List<Material>>` または重複グループのみ保持）を作り、`DuplicateMaterialCollector`でアバタールート時のみ計算（`ParameterUsageCollector`/`DownloadSizeCollector`と同じ「IsAvatarRootでのみ計算」パターンが流用できる。比較対象は`rootStats.SharedMaterials`で十分、選択サブツリーごとに変える必要性は薄い）。Drawer側は計算結果を読むだけにする。
- 見積: 小〜中（既存パターンの横展開なので実装リスクは低い）。

---

## 🟡 優先度Medium

### 2. VRC公式パフォーマンス計算(`AvatarPerformance.CalculatePerformanceStats`)が1回のキャッシュ再計算で複数回走る
- `DownloadSizeCollector`（[Editor/Collectors/DownloadSizeCollector.cs](Editor/Collectors/DownloadSizeCollector.cs)）は`ModelStatsEngine.Calculate`実行のたびにアバタールートで1回、`PerformanceRankUtility.Calculate`（＝VRC公式の全コンポーネントスキャン）を呼ぶ。
- `NdmfBuildHelper.ExecuteBuildAndCompare`（[Editor/Core/NdmfBuildHelper.cs](Editor/Core/NdmfBuildHelper.cs)）は内部で`ModelStatsEngine.Calculate(avatarRoot)`と`ModelStatsEngine.Calculate(processedAvatar)`を呼ぶ（＝それぞれの中でDownloadSizeCollector経由のVRC公式計算が1回ずつ走る）のに加えて、PC/Quest×Pre/Postの4回を明示的に追加で呼んでいる。
- 結果、「Build & Compare」を1回押すと`AvatarPerformance.CalculatePerformanceStats`が最大6回（うち2回はDownloadSizeCollector経由の重複）実行される。ボタン押下時のみなので致命的ではないが、無駄は無駄。
- 同様に`ParameterUsageCollector`（NDMFの`ParameterInfo.GetParametersForObject`、これも独自にアバター全体を再帰走査する）も、通常のヒエラルキー変更のたびに１回自動で走る。`ModelStatsEngine.OnHierarchyChanged`が全キャッシュを破棄する設計（[06_code_review.md](06_code_review.md)/[08_refactor_review.md](08_refactor_review.md)で意図的に選択した安全側の挙動）と組み合わさると、**アバターを表示しながら編集していると、VRC公式計算とNDMF ParameterInfo計算が階層変更のたびに毎回自動で再実行される**。複雑なアバターでは編集中の体感速度に影響しうる。
- **対応案（どちらか、または両方）**:
  - (a) `DownloadSizeCollector`がPC分を計算した結果を`NdmfBuildHelper`が使い回す（Quest分だけ追加計算）ようにして、最低でも重複2回分を削減する。
  - (b) `DownloadSizeCollector`/`ParameterUsageCollector`を「アバタールート選択時のみ遅延計算する」方式に変更する（現在のFold-outセクションはデフォルトで折りたたまれているため、開いたときに初めて計算する、等）。ただし他のセクションとの一貫性（常に最新値が見える）が崩れるため、要検討。
  - 最小限の対応として(a)から着手するのが低リスク。
- 見積: (a)は小、(b)は設計変更を伴うため中〜大。

### 3. `MiscPerformanceCollector`のBoneCountは非公式な単純合算で、VRC公式Rankの`boneCount`と一致しない場合がある
- [Editor/Collectors/MiscPerformanceCollector.cs:22](Editor/Collectors/MiscPerformanceCollector.cs#L22) `data.BoneCount += smr.bones?.Length ?? 0;`
- 複数のSkinnedMeshRendererが同じボーン（Armature）を共有している場合、単純合算だと同じボーンを複数回カウントする。一方、NDMFパネルに表示するVRC公式のPerformance Rank（[Editor/Core/PerformanceRankUtility.cs](Editor/Core/PerformanceRankUtility.cs)経由）の`boneCount`は重複排除された値になっている可能性が高い。
- 両方のパネルを見比べたユーザーが「ボーン数が違う」と混乱する可能性がある。
- **対応案**: 「その他Performance Rank項目」セクションの見出しかツールチップに、「配下集計は簡易値（重複排除なし）。公式ランクはNDMFパネル参照」といった注記を加える。厳密に直すなら`HashSet<Transform>`で重複排除する集計に変更するが、そうすると単純加算パターン（`Merge`で`+=`するだけ）から外れて特別扱いが必要になるため、まずは注記での対応を推奨。
- 見積: 注記のみなら小。重複排除の実装をするなら中。

---

## 🟢 優先度Low（既知・許容範囲だが記録しておく）

### 4. `RootCache`の複数アバターキャッシュに退避(eviction)ポリシーがない
- [Editor/Core/ModelStatsEngine.cs](Editor/Core/ModelStatsEngine.cs)の`_caches`は、ヒエラルキー変更が起きない限り増え続ける（１つのUnityセッション内で多数の異なるアバターを見て回った場合）。
- `OnHierarchyChanged`が全クリアするため実害は出にくいが、理論上は無制限に増える。現時点では実害が見えないため対応不要と判断。将来的にメモリが問題になったら、LRUで直近N件だけ保持する等を検討。

### 5. `ConstraintCollector.HasConstraintAncestor`は全ノードでO(depth)の祖先探索を行う
- [Editor/Collectors/ConstraintCollector.cs:71-79](Editor/Collectors/ConstraintCollector.cs#L71-L79)
- ノード数×階層深さのオーダーになるが、Collector内（＝キャッシュ計算時のみ）の処理であり毎フレームではないため、実務上のアバターサイズでは問題にならない想定。[09_feature_spec_dynamics.md](09_feature_spec_dynamics.md)で最初から許容している設計判断のため対応不要。

### 6. `AssetHealthCollector`が共有アセットに対して`AssetDatabase`検索を重複して行う
- [Editor/Collectors/AssetHealthCollector.cs](Editor/Collectors/AssetHealthCollector.cs)
- 複数ノードが同じテクスチャ/メッシュを共有している場合、`AssetDatabase.GetAssetPath`/`AssetImporter.GetAtPath`がノードの数だけ重複して呼ばれる。`ModelStatsUtility`にあるシェーダープロパティキャッシュ（[06_code_review.md](06_code_review.md) #7で指摘済み、未対応）と同様の性質の無駄。まとめて直すなら、Collector側で「このキャッシュ計算1回の中で既にチェック済みのアセット」を`HashSet<Object>`で憶えておき、2回目以降はスキップする、という軽量な対応で十分。
- 見積: 小。

### 7. （情報共有）`ModelStatsUtility.GetTexturesFromMaterial`のシェーダープロパティ列挙は依然未キャッシュ（[06_code_review.md](06_code_review.md) #7、対応版で継続指摘）
- 今回の変更で`AssetHealthCollector`・`DuplicateMaterialDrawer`双方が同様に「シェーダーの全プロパティを`ShaderUtil`で舐める」処理を追加しており、この種の処理が複数箇所に増えてきている。`Dictionary<Shader, (string name, ShaderUtil.ShaderPropertyType type)[]>`のようなプロパティキャッシュを`ModelStatsUtility`に用意し、`GetTexturesFromMaterial`・`AssetHealthCollector`・`DuplicateMaterialDrawer`の3箇所で共有すると、上記#1の対応（DuplicateMaterialのCollector化）と同時にまとめて片付けられる。
- 見積: 中（#1の対応と合わせて実施するのが効率的）。

---

## ✅ 良かった点（継続すべき設計）
- `IAddonData`パターンが今回の大量追加（PhysBone/Contact/Constraint/Perf/Health/Param/Size）で完全に実証された。コアエンジンに一切手を入れずに全部乗った。
- `PluginDiscovery`共通化のおかげで、新規Collector/Drawerの追加が「ファイルを置くだけ」で済むようになっている。
- ローカライズのファイル分割規約（機能ごとに`xx_foo.json`）が徹底されており、キー漏れが機械チェックで0件だった。
- 複数アバターキャッシュ化（`Dictionary<int, RootCache>`）により、[06_code_review.md](06_code_review.md) #2のバグと[08_refactor_review.md](08_refactor_review.md) #1の設計課題が同時に解消された。

---

## 実施順の提案
1. 🔴 #1 `DuplicateMaterialDrawer`のCollector化（体感パフォーマンスに直結、実装リスク低）
2. 🟡 #7 シェーダープロパティキャッシュの共通化（#1と同時にやると効率的）
3. 🟡 #2(a) VRC公式計算の重複呼び出し削減（DownloadSizeCollectorの結果をNdmfBuildHelperで再利用）
4. 🟡 #3 BoneCountの注記追加（低コストで混乱を防げる）
5. 🟢 #6 AssetHealthCollectorのアセット重複チェック削減
6. 🟢 #4, #5 は現状放置で問題なし（記録のみ）

いずれも実装前にこの計画をレビューしてから着手する想定。
