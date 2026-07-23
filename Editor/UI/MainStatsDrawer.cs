using UnityEditor;
using UnityEngine;
using net.bekobeko.modelstatsviewer.editor.core;
using net.bekobeko.modelstatsviewer.editor.localization;

namespace net.bekobeko.modelstatsviewer.editor.ui
{
	public class MainStatsDrawer : IModelStatsDrawer
	{
		public int Priority => 0;
		public string SectionId => "MainStats";
		public string SectionNameKey => "Prefs.Section.MainStats";

		public void OnGUI(GameObject target, NodeStats currentStats, NodeStats rootStats)
		{
			DrawStatLine(Localization.Get("Main.Vertices"), currentStats.Vertices, rootStats.Vertices);
			DrawStatLine(Localization.Get("Main.Triangles"), currentStats.Triangles, rootStats.Triangles);
			DrawVramLine(Localization.Get("Main.Vram"), currentStats.VramUsage, rootStats.VramUsage);
		}

		private void DrawStatLine(string label, StatValue<int> cur, StatValue<int> rt)
		{
			EditorGUILayout.LabelField(label, $"{cur.Default:N0} / {rt.Default:N0}", EditorStyles.boldLabel);
		}

		private void DrawVramLine(string label, StatValue<long> cur, StatValue<long> rt)
		{
			string curStr = ModelStatsUtility.FormatBytes(cur.Default);
			string rtStr = ModelStatsUtility.FormatBytes(rt.Default);
			EditorGUILayout.LabelField(label, $"{curStr} / {rtStr}", EditorStyles.boldLabel);
		}
	}
}
