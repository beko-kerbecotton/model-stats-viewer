#if HAS_NDMF
using System.Linq;
using UnityEditor;
using UnityEngine;
using nadena.dev.ndmf;
using net.bekobeko.modelstatsviewer.editor.core;
using net.bekobeko.modelstatsviewer.editor.collectors;
using net.bekobeko.modelstatsviewer.editor.localization;

namespace net.bekobeko.modelstatsviewer.editor.ui.dynamics
{
	/// <summary>
	/// Expression Parametersのbit使用量サマリーと個別パラメータ一覧を表示するセクション
	/// </summary>
	public class ParameterUsageDrawer : IModelStatsDrawer
	{
		public int Priority => 5;
		public string SectionId => "ParameterUsage";
		public string SectionNameKey => "Prefs.Section.ParameterUsage";

		private const string FoldKey = "msv_param_fold";
		private const int BitBudget = 256;

		public void OnGUI(GameObject target, NodeStats currentStats, NodeStats rootStats)
		{
			var data = rootStats.GetAddonData<ParameterUsageAddonData>();
			if (!data.HasData) return;

			int totalBits = data.Parameters.Sum(p => p.BitUsage);
			int syncedCount = data.Parameters.Count(p => p.BitUsage > 0);

			bool isFolded = EditorPrefs.GetBool(FoldKey, false);
			EditorGUI.indentLevel++;
			bool nextFolded = EditorGUILayout.Foldout(isFolded,
				string.Format(Localization.Get("Param.Title"), syncedCount, totalBits, BitBudget), true);
			EditorGUI.indentLevel--;

			if (nextFolded != isFolded) EditorPrefs.SetBool(FoldKey, nextFolded);
			if (!nextFolded) return;

			using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
			{
				if (totalBits > BitBudget)
				{
					EditorGUILayout.HelpBox(Localization.Get("Param.OverBudget"), MessageType.Warning);
				}

				foreach (var p in data.Parameters.OrderByDescending(p => p.BitUsage))
				{
					if (p != null) DrawParameter(p);
				}
			}
		}

		private void DrawParameter(ProvidedParameter p)
		{
			using (new EditorGUILayout.HorizontalScope())
			{
				string name = p.IsHidden ? $"{p.EffectiveName} ({Localization.Get("Param.Hidden")})" : p.EffectiveName;
				EditorGUILayout.LabelField(name);
				GUILayout.FlexibleSpace();

				string typeLabel = p.IsAnimatorOnly ? Localization.Get("Param.AnimatorOnly") : (p.ParameterType?.ToString() ?? "-");
				GUILayout.Label(typeLabel, EditorStyles.miniLabel, GUILayout.Width(70));
				GUILayout.Label($"{p.BitUsage} bit", EditorStyles.miniLabel, GUILayout.Width(45));
				GUILayout.Label(p.Plugin?.DisplayName ?? "-", EditorStyles.miniLabel, GUILayout.Width(160));
			}
		}
	}
}
#endif
