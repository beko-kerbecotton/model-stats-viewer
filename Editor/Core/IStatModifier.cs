namespace net.bekobeko.modelstatsviewer.editor.core
{
	/// <summary>
	/// 収集・マージが終わった後の最終的な数値(Modified)を修正するためのインターフェース
	/// </summary>
	public interface IStatModifier
	{
		/// <summary>
		/// 修正の実行優先度
		/// </summary>
		int Priority { get; }

		/// <summary>
		/// 最終集計されたNodeStatsの数値を書き換える
		/// </summary>
		void ApplyModification(NodeStats stats);
	}
}