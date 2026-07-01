using UnityEngine;

namespace net.bekobeko.modelstatsviewer.editor.core
{
	/// <summary>
	/// ノード(GameObject)を走査する際に、統計データを収集するためのインターフェース
	/// </summary>
	public interface IModelStatCollector
	{
		/// <summary>
		/// 実行優先度。数値が小さいほど先に実行される
		/// </summary>
		int Priority { get; }

		/// <summary>
		/// 指定されたGameObjectを解析し、NodeStatsにデータを書き込む
		/// </summary>
		/// <param name="go">解析対象のオブジェクト</param>
		/// <param name="stats">書き込み先のデータコンテナ</param>
		void ProcessNode(GameObject go, NodeStats stats);
	}
}
