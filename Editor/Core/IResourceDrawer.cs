using UnityEngine;
using net.bekobeko.modelstatsviewer.editor.core;

namespace net.bekobeko.modelstatsviewer.editor.ui
{
	/// <summary>
	/// リソースアイテム描画インターフェース
	/// </summary>
	public interface IResourceDrawer
	{
		/// <summary>
		/// アイテムの描画処理
		/// </summary>
		void DrawItem(Object obj, NodeStats currentStats, NodeStats rootStats);
	}
}