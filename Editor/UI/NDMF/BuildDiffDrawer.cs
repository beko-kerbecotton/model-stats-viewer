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
		public string SectionId => "BuildDiff";
		public string SectionNameKey => "Prefs.Section.BuildDiff";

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

			bool anyRendered = TryGetRatings(pre, post, AvatarPerformanceCategory.Overall, out var overallPre, out var overallPost);
			if (anyRendered) DrawRankLine(AvatarPerformanceCategory.Overall, overallPre, overallPost, true);

			foreach (AvatarPerformanceCategory category in Enum.GetValues(typeof(AvatarPerformanceCategory)))
			{
				if (category == AvatarPerformanceCategory.Overall) continue;
				if (!TryGetRatings(pre, post, category, out var preRating, out var postRating)) continue;

				anyRendered = true;
				bool isExcellentBoth = preRating == PerformanceRating.Excellent && postRating == PerformanceRating.Excellent;
				if (!showAll && isExcellentBoth) continue;

				DrawRankLine(category, preRating, postRating, false);
			}

			if (!anyRendered)
			{
				EditorGUILayout.HelpBox(Localization.Get("NDMF.RankUnavailable"), MessageType.Warning);
			}
		}

		/// <summary>
		/// AvatarPerformanceCategoryの列挙値の中には、このSDKバージョンの
		/// GetPerformanceRatingForCategory内部実装が対応しておらず例外を投げるものが混在しているため、
		/// 1カテゴリの失敗が画面全体を壊さないよう安全に取得する。
		/// </summary>
		private static bool TryGetRatings(AvatarPerformanceStats pre, AvatarPerformanceStats post,
			AvatarPerformanceCategory category, out PerformanceRating preRating, out PerformanceRating postRating)
		{
			try
			{
				preRating = pre.GetPerformanceRatingForCategory(category);
				postRating = post.GetPerformanceRatingForCategory(category);
				return true;
			}
			catch (Exception)
			{
				preRating = default;
				postRating = default;
				return false;
			}
		}

		private void DrawRankLine(AvatarPerformanceCategory category, PerformanceRating preRating, PerformanceRating postRating, bool bold)
		{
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
