using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using net.bekobeko.modelstatsviewer.editor.core;
using net.bekobeko.modelstatsviewer.editor.collectors;
using net.bekobeko.modelstatsviewer.editor.localization;

namespace net.bekobeko.modelstatsviewer.editor.ui.performance
{
	/// <summary>
	/// NDMF/AAO等の非破壊改変ワークフローとの相性に関わるアセットのインポート設定の警告を表示するセクション
	/// </summary>
	public class AssetHealthDrawer : IModelStatsDrawer
	{
		public int Priority => 40;
		public string SectionId => "AssetHealth";
		public string SectionNameKey => "Prefs.Section.AssetHealth";

		private const string FoldKey = "msv_health_fold";

		public void OnGUI(GameObject target, NodeStats currentStats, NodeStats rootStats)
		{
			var data = currentStats.GetAddonData<AssetHealthAddonData>();

			int totalIssues = data.ReadWriteDisabledMeshes.Count + data.ReadWriteEnabledTextures.Count
				+ data.MipmapStreamingDisabledTextures.Count + data.BlendShapeNormalsCalculateMeshes.Count
				+ data.ObjectsWithMissingScripts.Count + data.RenderersWithMissingMaterialSlots.Count
				+ data.MaterialsWithMissingShader.Count;
			if (totalIssues == 0) return;

			bool isFolded = EditorPrefs.GetBool(FoldKey, true);
			EditorGUI.indentLevel++;
			bool nextFolded = EditorGUILayout.Foldout(isFolded, $"{Localization.Get("Health.Title")} ({totalIssues})", true);
			EditorGUI.indentLevel--;

			if (nextFolded != isFolded) EditorPrefs.SetBool(FoldKey, nextFolded);
			if (!nextFolded) return;

			using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
			{
				DrawGroup(Localization.Get("Health.MeshReadWrite"), data.ReadWriteDisabledMeshes);
				DrawGroup(Localization.Get("Health.TextureReadWrite"), data.ReadWriteEnabledTextures);
				DrawGroup(Localization.Get("Health.MipmapStreaming"), data.MipmapStreamingDisabledTextures);
				DrawGroup(Localization.Get("Health.BlendShapeNormals"), data.BlendShapeNormalsCalculateMeshes);
				DrawGroup(Localization.Get("Health.MissingScript"), data.ObjectsWithMissingScripts);
				DrawGroup(Localization.Get("Health.MissingMaterialSlot"), data.RenderersWithMissingMaterialSlots);
				DrawGroup(Localization.Get("Health.MissingShader"), data.MaterialsWithMissingShader);
			}
		}

		private void DrawGroup<T>(string label, HashSet<T> items) where T : Object
		{
			if (items.Count == 0) return;

			EditorGUILayout.LabelField($"{label} ({items.Count})", EditorStyles.boldLabel);
			foreach (var item in items)
			{
				if (item == null) continue;
				EditorGUILayout.ObjectField(item, typeof(T), false);
			}
		}
	}
}
