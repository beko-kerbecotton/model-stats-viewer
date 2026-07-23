using UnityEditor;
using UnityEngine;
using net.bekobeko.modelstatsviewer.editor.core;
using net.bekobeko.modelstatsviewer.editor.localization;

namespace net.bekobeko.modelstatsviewer.editor.ui.performance
{
	/// <summary>
	/// アバター単位のダウンロードサイズ・非圧縮サイズを表示するセクション（VRAM使用量とは別の指標）
	/// </summary>
	public class DownloadSizeDrawer : IModelStatsDrawer
	{
		public int Priority => 3;
		public string SectionId => "DownloadSize";
		public string SectionNameKey => "Prefs.Section.DownloadSize";

		public void OnGUI(GameObject target, NodeStats currentStats, NodeStats rootStats)
		{
			var data = rootStats.GetAddonData<DownloadSizeAddonData>();
			if (!data.HasData) return;

			EditorGUILayout.LabelField(Localization.Get("Size.Download"), ModelStatsUtility.FormatBytes(data.DownloadSizeBytes));
			EditorGUILayout.LabelField(Localization.Get("Size.Uncompressed"), ModelStatsUtility.FormatBytes(data.UncompressedSizeBytes));
		}
	}
}
