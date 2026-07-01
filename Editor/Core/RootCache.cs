using System.Collections.Generic;

namespace net.bekobeko.modelstatsviewer.editor.core
{
	/// <summary>
	/// アバター(ルートオブジェクト)単位での解析結果を保持するキャッシュ
	/// </summary>
	public class RootCache
	{
		public double CalculationTimeMs;
		/// <summary>
		/// キャッシュが作成された際のグローバルバージョン。再計算が必要かの判定に使用する
		/// </summary>
		public long Version;

		/// <summary>
		/// ルートオブジェクトのタグ。タグ変更による再計算判定用
		/// </summary>
		public string RootTag;

		/// <summary>
		/// GameObjectのInstanceIDをキーとした、各ノードの統計データ
		/// </summary>
		public readonly Dictionary<int, NodeStats> NodeMap = new Dictionary<int, NodeStats>();
	}
}