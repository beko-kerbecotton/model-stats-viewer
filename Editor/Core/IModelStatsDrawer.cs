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
		/// Preferencesでの表示ON/OFF管理・EditorPrefsキーに使う一意なセクションID
		/// </summary>
		string SectionId { get; }

		/// <summary>
		/// Preferences画面に表示するセクション名のローカライズキー
		/// </summary>
		string SectionNameKey { get; }

		/// <summary>
		/// 描画処理
		/// </summary>
		void OnGUI(GameObject target, NodeStats currentStats, NodeStats rootStats);
	}
}