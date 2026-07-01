# 追加機能の提案（アバター改変者向け）

ユーザー要望（PhysBone/Contact/Constraint/パラメータ/その他Performance Rank項目）以外で、アバター改変・最適化の現場でよく困る点から、表示すると便利そうなものを挙げる。優先度は主観だが、実装コストが低い順にも触れる。

## 1. VRC公式パフォーマンスランク（Excellent〜VeryPoor）のバッジ表示 【一番のおすすめ・実装決定】
- 今回追加する項目のほとんど（PolyCount, PhysBone*, ContactCount, ConstraintsCount, LightCount等）は、そのままVRChat公式のAvatar Performance Rankingのカテゴリと一致している。
- 現状のツールは生の数値（頂点数など）を出すだけで、「その数値がPC/Questでどのランクに該当するか」は表示していない。せっかく同じカテゴリを揃えるなら、各項目に公式のExcellent/Good/Medium/Poor/VeryPoor相当の色バッジ（Unity公式のPerformance欄と同じ配色）を添えると、「数値の意味」が改変者に一目で伝わる。
- 閾値テーブルはVRChat公式ドキュメント（Avatar Performance Ranking System）で公開されているため、それをハードコードするか、可能であれば`com.vrchat.base`内の判定ロジックにリフレクションでアクセスする（`ModelStatsUtility.GetStorageMemorySize`が`TextureUtil`にリフレクションでアクセスしているのと同じ手法が使える）。
- PC/Quest両対応を意識するアバターも多いので、「PC基準」「Quest基準」を切り替えられるとなお良い。
- **表示場所はNDMFビルド差分パネル（`BuildDiffDrawer`）が本命**（詳細は [09_feature_spec_dynamics.md](09_feature_spec_dynamics.md) #20）。ビルド後の状態こそが実際にVRChatがランク判定する対象に近いため、「事実上のPerformance Rank測定」として扱ってよい、との方針。

## 2. 未使用（どこからも参照されていない）マテリアル/テクスチャの検出
- 既存の`ResourceInventory`は「誰が使っているか」の順引き/逆引きの仕組みを既に持っているので、「登録されているが`Inventory.GetContexts`が空」＝実質未使用、という判定は追加コストがほぼゼロで作れる。
- 改変中にRendererの参照を外し忘れた古いマテリアル/テクスチャがアセットフォルダに残るのはよくある事故なので、警告表示があると掃除がしやすい。

## 3. アセットのインポート設定に関する警告（訂正版・実装決定）
- ~~当初「Read/Write Enabledなメッシュを警告」として提案したが、これは誤り~~。NDMF/Avatar Optimizer等の非破壊改変ワークフローでは、ビルド時にメッシュ/テクスチャを読み書きする必要があるため、**編集中はRead/Write有効（ON）が推奨**。最終ビルド時にAAO等が自動でOFFへ最適化するので、事前に手動でOFFにする方が害になる。
- 実装するのは以下の警告（詳細: [09_feature_spec_dynamics.md](09_feature_spec_dynamics.md) #19）:
  - メッシュ Read/Write が**無効**になっている → 警告（ONを推奨）
  - テクスチャ Read/Write が**無効**になっている → 警告（ONを推奨）
  - Mipmap Streamingが**無効** → 警告（VRAM最適化のため有効推奨）
  - BlendShape Normalsが「Calculate（再計算）」になっている → 警告（ビルド時間増加・シェーディング崩れの原因）

## 4. Missing（null化した）コンポーネント参照・Missing Scriptの検出
- 改変を繰り返すうちに「アセット削除でnullになった参照」や「Missing Script」が紛れ込むことがある。既存の走査ロジック（リフレクションで各コンポーネントを辿る土台）に相性が良い検出項目。

## 5. 重複マテリアルインスタンスの検出
- 見た目は同じ設定なのに「複製されて別インスタンスになっているマテリアル」（Rendererごとにマテリアルスロットが独立コピーされてしまっているケースなど）はドローコール増加の典型原因。`SharedMaterials`の内容（シェーダー+全プロパティ値）が一致するのに参照が別、というものを検出して警告できると最適化の助けになる。

## 6. Expression Menu ↔ Parameter の相互参照
- #15のパラメータ数表示と組み合わせて、「このパラメータをどのExpression Menuのどの項目が使っているか」「使われていない孤立パラメータはないか」まで見えると、パラメータ予算の無駄遣いに気づきやすい。

## 7. ダウンロードサイズ / 非圧縮サイズ（アバター単位）
- VRAM（表示用メモリ）とは別に、VRChatのPerformance Rankには「ダウンロードサイズ」「非圧縮サイズ」というアップロード容量観点のカテゴリがある。既存のVRAM表示と混同しないよう別項目として、アバタールートのサマリーに追加するのはコストが低い割に有用（特にQuest版のダウンロードサイズ制限に引っかかりやすいシーンで重宝する）。

---

2026-07-02 追記: #1・#3 を含め、上記提案は #2/#4/#5/#6/#7 も含めて**すべて実装する方針が確定**した（`04_current_task.md`参照）。優先度の高いもの（#14〜#20の基盤系）から順に着手する。
