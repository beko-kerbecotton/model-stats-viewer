using UnityEngine;
using VRC.SDKBase.Validation.Performance;
using VRC.SDKBase.Validation.Performance.Stats;

namespace net.bekobeko.modelstatsviewer.editor.core
{
	/// <summary>
	/// VRChat公式のAvatarPerformanceStats計算器を呼び出し、公式のPerformance Rank判定をそのまま流用するためのユーティリティ
	/// </summary>
	public static class PerformanceRankUtility
	{
		/// <summary>
		/// 指定したアバターの公式Performance Statsを計算する
		/// </summary>
		public static AvatarPerformanceStats Calculate(GameObject avatarRoot, bool isMobilePlatform)
		{
			if (avatarRoot == null) return null;

			var stats = new AvatarPerformanceStats(isMobilePlatform);
			AvatarPerformance.CalculatePerformanceStats(avatarRoot.name, avatarRoot, stats, isMobilePlatform);
			return stats;
		}

		/// <summary>
		/// Unity公式インスペクタ風の配色でランクに対応する色を返す
		/// </summary>
		public static Color GetRatingColor(PerformanceRating rating)
		{
			switch (rating)
			{
				case PerformanceRating.Excellent: return new Color(0.20f, 0.55f, 0.85f);
				case PerformanceRating.Good: return new Color(0.30f, 0.70f, 0.30f);
				case PerformanceRating.Medium: return new Color(0.85f, 0.75f, 0.20f);
				case PerformanceRating.Poor: return new Color(0.90f, 0.50f, 0.15f);
				case PerformanceRating.VeryPoor: return new Color(0.85f, 0.25f, 0.25f);
				default: return Color.gray;
			}
		}
	}
}
