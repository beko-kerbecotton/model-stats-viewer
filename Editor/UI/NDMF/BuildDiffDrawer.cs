using System;
using UnityEditor;
using UnityEngine;
using VRC.SDKBase.Validation.Performance;
using VRC.SDKBase.Validation.Performance.Stats;
using net.bekobeko.modelstatsviewer.editor.core;
using net.bekobeko.modelstatsviewer.editor.localization;

namespace net.bekobeko.modelstatsviewer.editor.ui.ndmf
{
	public class BuildDiffDrawer : IModelStatsDrawer
	{
		public int Priority => 1000;

		private const string BuildFoldKey = "net.bekobeko.modelstats.buildfolded";
		private const string PlatformKey = "net.bekobeko.modelstats.rankplatform";
		private const string ShowAllKey = "net.bekobeko.modelstats.rankshowall";

		public void OnGUI(GameObject target, NodeStats currentStats, NodeStats rootStats)
		{
#if HAS_NDMF
			bool isFolded = EditorPrefs.GetBool(BuildFoldKey, false);
			EditorGUI.indentLevel++;
			bool nextFolded = EditorGUILayout.Foldout(isFolded, Localization.Get("NDMF.BuildAndCompare"), true);
			EditorGUI.indentLevel--;

			if (nextFolded != isFolded) EditorPrefs.SetBool(BuildFoldKey, nextFolded);

			if (nextFolded)
			{
				using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
				{
					if (GUILayout.Button(Localization.Get("NDMF.BuildButton"), EditorStyles.miniButton))
					{
						var avatarRoot = target.transform.root.gameObject;
						NdmfBuildHelper.ExecuteBuildAndCompare(avatarRoot);
					}

					var diffRoot = target.transform.root.gameObject;
					var diff = ModelStatsEngine.GetBuildDiff(diffRoot);
					if (diff != null && diff.hasData)
					{
						if (DirtyCheckUtility.ComputeFingerprint(diffRoot) != diff.buildFingerprint)
						{
							EditorGUILayout.HelpBox(Localization.Get("NDMF.Dirty"), MessageType.Warning);
						}

						if (diff.hasChanges)
						{
							EditorGUILayout.LabelField(Localization.Get("NDMF.BuildDiff"), EditorStyles.boldLabel);
							EditorGUILayout.LabelField(string.Format(Localization.Get("NDMF.DiffVertices"), diff.preBuildVertices, diff.postBuildVertices, FormatDelta(diff.verticesDelta)));
							EditorGUILayout.LabelField(string.Format(Localization.Get("NDMF.DiffTriangles"), diff.preBuildTriangles, diff.postBuildTriangles, FormatDelta(diff.trianglesDelta)));
							EditorGUILayout.LabelField(string.Format(Localization.Get("NDMF.DiffVram"), ModelStatsUtility.FormatBytes(diff.preBuildVram), ModelStatsUtility.FormatBytes(diff.postBuildVram), FormatVramDelta(diff.vramDelta)));
							EditorGUILayout.LabelField(string.Format(Localization.Get("NDMF.DiffMaterials"), diff.preBuildMaterialCount, diff.postBuildMaterialCount, FormatDelta(diff.materialCountDelta)));
							EditorGUILayout.LabelField(string.Format(Localization.Get("NDMF.DiffTextures"), diff.preBuildTextureCount, diff.postBuildTextureCount, FormatDelta(diff.textureCountDelta)));
						}
						else
						{
							EditorGUILayout.HelpBox(Localization.Get("NDMF.NoChanges"), MessageType.Info);
						}

						DrawPerformanceRank(diff);
					}
				}
			}
#endif
		}

		private static string FormatDelta(long value)
		{
			if (value > 0) return $"+{value:N0}";
			if (value < 0) return $"{value:N0}";
			return "±0";
		}

		private static string FormatVramDelta(long bytes)
		{
			if (bytes == 0) return "±0 B";
			string prefix = bytes > 0 ? "+" : "-";
			return $"{prefix}{ModelStatsUtility.FormatBytes(Math.Abs(bytes))}";
		}

#if HAS_NDMF
		private void DrawPerformanceRank(BuildDiffData diff)
		{
			if (diff.preBuildPerfStatsPC == null || diff.postBuildPerfStatsPC == null) return;

			EditorGUILayout.Space();
			bool isMobile = EditorPrefs.GetBool(PlatformKey, false);
			bool showAll = EditorPrefs.GetBool(ShowAllKey, false);

			using (new EditorGUILayout.HorizontalScope())
			{
				EditorGUILayout.LabelField(Localization.Get("NDMF.RankTitle"), EditorStyles.boldLabel);
				GUILayout.FlexibleSpace();
				string[] options = { "PC", "Quest" };
				int idx = isMobile ? 1 : 0;
				int newIdx = EditorGUILayout.Popup(idx, options, GUILayout.Width(70));
				if (newIdx != idx) EditorPrefs.SetBool(PlatformKey, newIdx == 1);
			}

			bool nextShowAll = EditorGUILayout.ToggleLeft(Localization.Get("NDMF.RankShowAll"), showAll, EditorStyles.miniLabel);
			if (nextShowAll != showAll) EditorPrefs.SetBool(ShowAllKey, nextShowAll);

			var pre = isMobile ? diff.preBuildPerfStatsQuest : diff.preBuildPerfStatsPC;
			var post = isMobile ? diff.postBuildPerfStatsQuest : diff.postBuildPerfStatsPC;
			if (pre == null || post == null) return;

			DrawRankLine(AvatarPerformanceCategory.Overall, pre, post, true);
			foreach (AvatarPerformanceCategory category in Enum.GetValues(typeof(AvatarPerformanceCategory)))
			{
				if (category == AvatarPerformanceCategory.Overall) continue;

				var preRating = pre.GetPerformanceRatingForCategory(category);
				var postRating = post.GetPerformanceRatingForCategory(category);
				bool isExcellentBoth = preRating == PerformanceRating.Excellent && postRating == PerformanceRating.Excellent;
				if (!showAll && isExcellentBoth) continue;

				DrawRankLine(category, pre, post, false);
			}
		}

		private void DrawRankLine(AvatarPerformanceCategory category, AvatarPerformanceStats pre, AvatarPerformanceStats post, bool bold)
		{
			var preRating = pre.GetPerformanceRatingForCategory(category);
			var postRating = post.GetPerformanceRatingForCategory(category);

			using (new EditorGUILayout.HorizontalScope())
			{
				EditorGUILayout.LabelField(category.ToString(), bold ? EditorStyles.boldLabel : EditorStyles.label, GUILayout.Width(170));
				DrawRatingBadge(preRating);
				GUILayout.Label("→", GUILayout.Width(16));
				DrawRatingBadge(postRating);
			}
		}

		private void DrawRatingBadge(PerformanceRating rating)
		{
			var style = new GUIStyle(EditorStyles.miniLabel)
			{
				fontStyle = FontStyle.Bold,
				normal = { textColor = Color.white },
				alignment = TextAnchor.MiddleCenter
			};

			var content = new GUIContent(AvatarPerformanceStats.GetPerformanceRatingDisplayName(rating));
			var size = style.CalcSize(content);
			Rect rect = GUILayoutUtility.GetRect(size.x + 8, 18, GUILayout.Width(size.x + 8));

			EditorGUI.DrawRect(rect, PerformanceRankUtility.GetRatingColor(rating));
			GUI.Label(rect, content, style);
		}
#endif
	}
}
