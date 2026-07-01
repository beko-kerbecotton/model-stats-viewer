# Current Task

## 📋 タスク一覧

### ✅ 完了済み

| # | タスク | 完了日 |
|---|--------|--------|
| 1 | キャッシュ自動破棄の実装 | 2026-06-19 |
| 2 | FindAvatarRoot の null チェック追加 | 2026-06-19 |
| 3 | テクスチャスキャンの重複解消 | 2026-06-19 |
| 4 | 命名規則の修正（isAvatarRoot → IsAvatarRoot） | 2026-06-19 |
| 5 | IModelStatCollctor.cs → IModelStatCollector.cs | 2026-06-19 |
| 6 | ResourceDrawerRegistry/SectionDrawer の移動 | 2026-06-19 |
| 7 | Drawers/ → UI/ リネーム | 2026-06-19 |
| 8 | ローカライゼーション typo 修正 | 2026-06-19 |
| 9 | 言語選択UI改善（ドロップダウン） | 2026-06-19 |
| 10 | VRChat Avatar でないオブジェクト対応 | 2026-06-19 |
| 11 | ローカライゼーション多言語対応 | 2026-06-19 |
| 12 | NDMF連携 - ビルド前後の統計比較 | 2026-06-20 |
| 13 | `.gitignore`の`*.meta`除外を修正し、`.meta`ファイルを全てコミットする（[06_code_review.md](06_code_review.md) #1） | 2026-07-02 |
| 15 | `ModelStatsEngine`のキャッシュ命中判定を`root.name`比較から`GetInstanceID()`比較に修正（[06_code_review.md](06_code_review.md) #2） | 2026-07-02 |
| 16 | その他 VRChat Performance Rank 項目のカウント表示（Light/Particle/Cloth等。詳細: [09_feature_spec_dynamics.md](09_feature_spec_dynamics.md) #18） | 2026-07-02 |
| 17 | アセットヘルスチェック警告（Mesh/Texture R/W無効、Mipmap Streaming無効、BlendShape Normals=Calculate。詳細: [09_feature_spec_dynamics.md](09_feature_spec_dynamics.md) #19） | 2026-07-02 |

### 📅 未着手

| # | タスク | 優先度 |
|---|--------|--------|
| 14 | Dirtyチェック | 低 |
| 18 | PhysBone / PhysBoneColliderの表示（コンポーネント数・影響Transform数の両方、参照Colliderへのジャンプ表示。詳細: [09_feature_spec_dynamics.md](09_feature_spec_dynamics.md) #14） | 中 |
| 19 | Contactsの表示（Sender/Receiverのタグ、同一アバター内の反応候補一覧。詳細: [09_feature_spec_dynamics.md](09_feature_spec_dynamics.md) #17） | 中 |
| 20 | Constraintの表示（自身のSources表示＋祖先方向のConstraint検知警告。詳細: [09_feature_spec_dynamics.md](09_feature_spec_dynamics.md) #16） | 中 |
| 21 | NDMFビルド差分パネルへのVRC公式Performance Rankバッジ統合（詳細: [09_feature_spec_dynamics.md](09_feature_spec_dynamics.md) #20, [10_feature_suggestions.md](10_feature_suggestions.md) #1） | 中 |
| 22 | Animationパラメータ数の表示（Modular Avatar対応、256bit予算＋個別パラメータ一覧。詳細: [09_feature_spec_dynamics.md](09_feature_spec_dynamics.md) #15） | 中 |
| 23 | 未使用マテリアル/テクスチャの検出（[10_feature_suggestions.md](10_feature_suggestions.md) #2） | 中 |
| 24 | Missing参照・Missing Scriptの検出（[10_feature_suggestions.md](10_feature_suggestions.md) #4） | 中 |
| 25 | 重複マテリアルインスタンスの検出（[10_feature_suggestions.md](10_feature_suggestions.md) #5） | 低 |
| 26 | Expression Menu ↔ Parameter 相互参照表示（[10_feature_suggestions.md](10_feature_suggestions.md) #6、#22の後） | 低 |
| 27 | ダウンロードサイズ/非圧縮サイズの表示（[10_feature_suggestions.md](10_feature_suggestions.md) #7） | 低 |
| 28 | ローカライズ重複ファイル（プレフィックス無し`ndmf.json`）の整理・統合（[06_code_review.md](06_code_review.md) #5） | 低 |
| 29 | 設計ドキュメント（01/02/05）を現在の実装状況に合わせて更新（未実装の✅表記の見直し。[06_code_review.md](06_code_review.md) #3） | 低 |
| 30 | プラグイン探索（リフレクション）の共通ヘルパー化（[08_refactor_review.md](08_refactor_review.md) #2） | 低 |

### ❌ 削除されたタスク

| # | タスク | 理由 |
|---|--------|------|
| - | TreeView描画拡張 | 不要と判断 |
| - | 警告ナビゲーション | 不要と判断 |
