using UnityEngine;
using net.bekobeko.modelstatsviewer.editor.core;

namespace net.bekobeko.modelstatsviewer.editor.ui
{
	/// <summary>
	/// モデル統計のセクション描画インターフェース
	/// </summary>
	public interface IModelStatsDrawer
	{
		/// <summary>
		/// 表示優先度
		/// </summary>
		int Priority { get; }

		/// <summary>
		/// 描画処理
		/// </summary>
		void OnGUI(GameObject target, NodeStats currentStats, NodeStats rootStats);
	}
}