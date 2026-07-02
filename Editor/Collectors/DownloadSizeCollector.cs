using UnityEngine;
using net.bekobeko.modelstatsviewer.editor.core;

namespace net.bekobeko.modelstatsviewer.editor.collectors
{
	/// <summary>
	/// VRChat公式のAvatarPerformanceStatsからダウンロードサイズ・非圧縮サイズを取得するコレクター
	/// </summary>
	public class DownloadSizeCollector : IModelStatCollector
	{
		public int Priority => 200;

		public void ProcessNode(GameObject go, NodeStats stats)
		{
			if (!stats.IsAvatarRoot) return;

			var perf = PerformanceRankUtility.Calculate(go, false);
			if (perf == null) return;

			var data = stats.GetAddonData<DownloadSizeAddonData>();
			data.DownloadSizeBytes = perf.downloadSizeBytes ?? 0;
			data.UncompressedSizeBytes = perf.uncompressedSizeBytes ?? 0;
			data.PcStats = perf;
			data.HasData = true;
		}
	}
}
