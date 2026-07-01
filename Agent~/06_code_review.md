# コードレビュー報告書

## 概要
`Editor/` ディレクトリ配下の全コードを対象に、以下の観点でレビューを行った。
- 単一責任の原則（一つのファイルが複数の機能を持っていないか）
- コードスタイルの一貫性（複数ファイルで別の書き方を行っていないか）
- 設計アーキテクチャとの整合性
- その他バグリスク・保守性に関する指摘

---

## 1. 重大な問題（修正推奨）

### 1-1. `NodeStats.cs` — `BuildDiffData` と `NodeStats` が同一ファイルに混在

**ファイル**: [`Editor/Core/NodeStats.cs`](/Editor/Core/NodeStats.cs:1)

`BuildDiffData`（ビルド前後の差分データ）と `NodeStats`（階層構造の統計データ）は役割が明確に異なる。
`BuildDiffData` は NDMF ビルド後の比較専用データであり、`NodeStats` はツリー走査時の統計コンテナである。
同一ファイルに置くことで `NodeStats` クラスの責務が曖昧になり、将来的な拡張時に混乱を招く。

**推奨**: `BuildDiffData` を別ファイル（例: `Editor/Core/BuildDiffData.cs`）に分離する。

---

### 1-2. `TextureAnalyzer.cs` — コレクターが VRAM 計算とテクスチャ抽出の二つの責務を持っている

**ファイル**: [`Editor/Collectors/TextureAnalyzer.cs`](/Editor/Collectors/TextureAnalyzer.cs:15-42)

`ProcessNode` 内で以下の二つの処理を行っている。
1. マテリアルからテクスチャを抽出して `SharedTextures` に追加
2. VRAM 使用量を計算して `VramUsage.Default` に加算

コレクターは「データの収集」に特化すべきであり、VRAM 計算は `AggregateAndCalculateVram`（`ModelStatsEngine`）で既に行われている。
この重複により、`TextureAnalyzer` が実行されたノードとその子ノードの VRAM が二重計上される可能性がある。

**推奨**: `TextureAnalyzer` はテクスチャ抽出のみに責務を限定し、VRAM 計算は `AggregateAndCalculateVram` に一元化する。

---

### 1-3. `BuildDiffDrawer.cs` — `FormatBytes` が `ModelStatsUtility.FormatBytes` と重複

**ファイル**: [`Editor/UI/NDMF/BuildDiffDrawer.cs`](/Editor/UI/NDMF/BuildDiffDrawer.cs:65-75)

`BuildDiffDrawer` 内に `FormatBytes` メソッドが独自に実装されているが、同じ機能が [`Editor/Core/ModelStatsUtility.cs`](/Editor/Core/ModelStatsUtility.cs:43-55) に存在する。
さらに、両者の実装が微妙に異なる。

| 項目 | `ModelStatsUtility.FormatBytes` | `BuildDiffDrawer.FormatBytes` |
|---|---|---|
| 0B のフォーマット | `$"{dblSByte:0} {Suffix[i]}"` | `$"{dblSByte:0} {Suffix[i]}"` |
| 小数点以下 | `$"{dblSByte:0.00} {Suffix[i]}"` | `$"{dblSByte:0.00} {Suffix[i]}"` |
| 使用単位 | B, KB, MB, GB, **TB** | B, KB, MB, GB（**TB なし**） |

**推奨**: `BuildDiffDrawer` から `FormatBytes` を削除し、`ModelStatsUtility.FormatBytes` を使用する。

---

### 1-4. `ModelStatsInspectorGUI.cs` — UI 層がエンジンの直接呼び出しと描画の両方を行っている

**ファイル**: [`Editor/ModelStatsInspectorGUI.cs`](/Editor/ModelStatsInspectorGUI.cs:77-118)

`DrawStatisticsUI` メソッド内で以下の処理が混在している。
1. `ModelStatsEngine.Calculate(root)` の呼び出し（データ取得）
2. `EditorPrefs` の読み書き（設定管理）
3. `EditorGUILayout` による描画

アーキテクチャドキュメント（`02_Archtecture.md`）では「UI層がデータやキャッシュの保持、および重い解析処理を行わないように徹底して分離すること」と明記されているが、`Calculate` の呼び出しが UI 層に含まれている。

**推奨**: エンジン呼び出しをラッパーやファサードに委譲し、UI 層は描画のみに集中させる。

---

## 2. 中程度の問題（改善推奨）

### 2-1. `NodeStats.cs` — `Merge` メソッドが複数の責務を持っている

**ファイル**: [`Editor/Core/NodeStats.cs`](/Editor/Core/NodeStats.cs:86-107)

`Merge` メソッドで以下の4種類のマージを行っている。
1. `Vertices` / `Triangles` の加算
2. `SharedMaterials` / `SharedTextures` の結合
3. `_addonDataMap` のマージ
4. `Inventory` のマージ

特に `_addonDataMap` のマージは `IAddonData.Merge` に委譲されているが、`Inventory` のマージは `NodeStats` 内で直接ループ処理されている。
マージロジックの責任分界が不統一。

**推奨**: `ResourceInventory` に `Merge` メソッドを追加し、マージロジックを各クラスに閉じ込める。

---

### 2-2. `ResourceInventory.cs` — `Map` が public フィールド

**ファイル**: [`Editor/Core/ResourceInventory.cs`](/Editor/Core/ResourceInventory.cs:9)

`Map` が `public` フィールドとして公開されており、外部から直接操作可能。
カプセル化の原則に反し、不意な変更のリスクがある。

**推奨**: `private` または `internal` に変更し、必要なアクセサメソッドのみを公開する。

---

### 2-3. `ModelStatsEngine.cs` — `Calculate` が static メソッドで状態を持つ

**ファイル**: [`Editor/Core/ModelStatsEngine.cs`](/Editor/Core/ModelStatsEngine.cs:74-99)

`ModelStatsEngine` は `static` クラスでありながら、`_cache`、`_globalVersion`、`_buildDiffs` などのインスタンス状態を持つ。
テストが困難で、状態の予期しない変更（特にドメインリロード時）のデバッグが難しい。

**推奨**: シングルトンパターンまたはインスタンスベースの設計を検討する。

---

### 2-4. `Localization.cs` — カスタム JSON パーサーの使用

**ファイル**: [`Editor/Localization/Localization.cs`](/Editor/Localization/Localization.cs:84-217)

JSON のパースにカスタム実装（`ParseJsonToDictionary`、`ParseEntry`）が使われている。
Unity には `JsonUtility` や `Newtonsoft.Json`（パッケージ追加可能）が存在し、カスタムパーサーはバグリスクが高い。
実際に、エスケープシーケンス（`\\`）の処理が不完全で、`value` が `null` になるケースがある。

**推奨**: `JsonUtility.FromJson` を使用するか、シリアライズ可能なデータ構造に変更する。

---

### 2-5. `MaterialItemDrawer.cs` — `DrawBadge` が UI 描画とロジックの混合

**ファイル**: [`Editor/UI/Material/MaterialItemDrawer.cs`](/Editor/UI/Material/MaterialItemDrawer.cs:97-118)

`DrawBadge` メソッドがバッジの描画を行っているが、`EditorGUI.DrawRect` と `GUI.Label` を直接使用しており、他の描画コード（`EditorGUILayout` ベース）とスタイルが異なる。
また、`fontSize = 14` は `EditorStyles.miniLabel` のデフォルトと異なり、一貫性がない。

**推奨**: `EditorGUILayout` ベースに統一するか、専用の `GUIStyle` を定義して一貫性を保つ。

---

## 3. 軽微な問題（参考指摘）

### 3-1. 命名の不統一

| パターン | 例 |
|---|---|
| `Default` / `Modified` | `StatValue<T>` |
| `preBuild` / `postBuild` | `BuildDiffData` |
| `cur` / `rt` | `MainStatsDrawer` の引数名 |

`cur` / `rt` は略語で可読性が低い。`current` / `root` に統一を推奨。

---

### 3-2. `ResourceSource.cs` — `readonly` フィールドとコンストラクタの冗長性

**ファイル**: [`Editor/Core/ResourceSource.cs`](/Editor/Core/ResourceSource.cs:3-21)

C# 9.0 以降では `record struct` または `init` プロパティを使用できるが、現在の実装は手動コンストラクタ。
特に `operator ==` / `operator !=` のオーバーロードは `record` で自動生成可能。

---

### 3-3. `RootCache.cs` — `RootTag` の使用箇所がない

**ファイル**: [`Editor/Core/RootCache.cs`](/Editor/Core/RootCache.cs:19)

`RootTag` が定義されているが、どこからも参照されていない。
不要なフィールドは削除すべき。

---

### 3-4. `ModelStatsEngine.cs` — `_buildDiffs` のスレッドセーフティ

**ファイル**: [`Editor/Core/ModelStatsEngine.cs`](/Editor/Core/ModelStatsEngine.cs:27)

Unity のメインスレッドでしか実行されないため実害はないが、将来的に非同期処理を導入する可能性がある場合は `ConcurrentDictionary` 等の使用を検討すべき。

---

### 3-5. `MeshCollector.cs` — `ProcessRenderer` の条件分岐

**ファイル**: [`Editor/Collectors/MeshCollector.cs`](/Editor/Collectors/MeshCollector.cs:28-68)

`ProcessRenderer` 内で `SkinnedMeshRenderer` かどうかの判定を再度行っているが、呼び出し元の `ProcessNode` で既に判定済み。
`ProcessRenderer` を `SkinnedMeshRenderer` 用と `MeshRenderer` 用に分割するか、`Renderer` から `Mesh` を取得するユーティリティメソッドに委譲すべき。

---

## 4. 設計アーキテクチャとの整合性チェック

| 項目 | 状況 | 備考 |
|---|---|---|
| UI層がエンジン処理を行っている | ❌ | `ModelStatsInspectorGUI` が `Calculate` を直接呼び出し |
| コレクターの優先度制御 | ✅ | `Priority` プロパティで制御 |
| アドオン機構 | ✅ | `IAddonData` インターフェースで拡張 |
| リソースドロワーの自動登録 | ✅ | `CustomResourceDrawerAttribute` + リフレクション |
| キャッシュのバージョン管理 | ✅ | `_globalVersion` で管理 |
| 名前空間の統一 | ⚠️ | `modelstatsviewer` に `tats` のタイポあり（`02_Archtecture.md` 記載の通り） |

---

## 5. 総合評価

全体的にインターフェース設計は良好で、コレクター・ドロワーの拡張機構は柔軟性が高い。
ただし、以下の点で改善の余地がある。

1. **ファイル単位の責務分離**: `NodeStats.cs`、`BuildDiffDrawer.cs` で機能の混在が見られる
2. **コードの重複**: `FormatBytes` の重複実装
3. **UI層とエンジン層の境界**: `Calculate` の呼び出しが UI 層に含まれている
4. **カスタム JSON パーサー**: 標準ライブラリへの置き換えを推奨

これらの修正により、保守性・テスト容易性が向上する。
