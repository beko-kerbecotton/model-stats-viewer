using VRC.SDKBase.Validation.Performance.Stats;

namespace net.bekobeko.modelstatsviewer.editor.core
{
	/// <summary>
	/// VRChat公式計算によるダウンロードサイズ・非圧縮サイズ（アバター単位、PC基準）
	/// </summary>
	public class DownloadSizeAddonData : IAddonData
	{
		public bool HasData;
		public long DownloadSizeBytes;
		public long UncompressedSizeBytes;

		/// <summary>
		/// 計算に使ったPC基準の`AvatarPerformanceStats`本体。NDMFビルド差分パネルのPerformance Rank計算が
		/// 同じPC基準の値を必要とする際、再計算せずにこれを再利用できる。
		/// </summary>
		public AvatarPerformanceStats PcStats;

		public void Merge(IAddonData other)
		{
			// アバタールート自身でのみ計算するため、子ノードからの合算は行わない
		}
	}
}
