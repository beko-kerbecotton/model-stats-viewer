using System;
using UnityEditor;
using UnityEngine;
using net.bekobeko.modelstatsviewer.editor.core;
using net.bekobeko.modelstatsviewer.editor.localization;

namespace net.bekobeko.modelstatsviewer.editor.ui.ndmf
{
	public class BuildDiffDrawer : IModelStatsDrawer
	{
		public int Priority => 1000;

		private const string BuildFoldKey = "net.bekobeko.modelstats.buildfolded";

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
	}
}
