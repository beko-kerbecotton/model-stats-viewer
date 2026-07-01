using System;
using VRC.SDKBase.Validation.Performance.Stats;

namespace net.bekobeko.modelstatsviewer.editor.core
{
	/// <summary>
	/// ビルド前後の差分データ
	/// </summary>
	[System.Serializable]
	public class BuildDiffData
	{
		public bool hasData;

		/// <summary>ビルド実行時点でのアバター構成の指紋。現在の指紋と異なる場合、構成が変わった(Dirty)と判断できる</summary>
		public string buildFingerprint;

		/// <summary>VRChat公式のPerformance Rank判定結果（ビルド前後・PC/Quest別）。未計算の場合はnull</summary>
		public AvatarPerformanceStats preBuildPerfStatsPC;
		public AvatarPerformanceStats postBuildPerfStatsPC;
		public AvatarPerformanceStats preBuildPerfStatsQuest;
		public AvatarPerformanceStats postBuildPerfStatsQuest;

		public int preBuildNodeCount;
		public int preBuildVertices;
		public int preBuildTriangles;
		public long preBuildVram;
		public int preBuildMaterialCount;
		public int preBuildTextureCount;

		public int postBuildNodeCount;
		public int postBuildVertices;
		public int postBuildTriangles;
		public long postBuildVram;
		public int postBuildMaterialCount;
		public int postBuildTextureCount;

		public int nodeCountDelta;
		public int verticesDelta;
		public int trianglesDelta;
		public long vramDelta;
		public int materialCountDelta;
		public int textureCountDelta;

		public bool hasChanges =>
			nodeCountDelta != 0 ||
			verticesDelta != 0 ||
			trianglesDelta != 0 ||
			vramDelta != 0 ||
			materialCountDelta != 0 ||
			textureCountDelta != 0;
	}
}
