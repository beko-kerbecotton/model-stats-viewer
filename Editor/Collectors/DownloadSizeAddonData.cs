using net.bekobeko.modelstatsviewer.editor.core;

namespace net.bekobeko.modelstatsviewer.editor.collectors
{
	/// <summary>
	/// VRChat公式計算によるダウンロードサイズ・非圧縮サイズ（アバター単位）
	/// </summary>
	public class DownloadSizeAddonData : IAddonData
	{
		public bool HasData;
		public long DownloadSizeBytes;
		public long UncompressedSizeBytes;

		public void Merge(IAddonData other)
		{
			// アバタールート自身でのみ計算するため、子ノードからの合算は行わない
		}
	}
}
