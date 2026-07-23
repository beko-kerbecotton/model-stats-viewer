using UnityEditor;
using UnityEngine;
using net.bekobeko.modelstatsviewer.editor.core;
using net.bekobeko.modelstatsviewer.editor.collectors;
using net.bekobeko.modelstatsviewer.editor.localization;

namespace net.bekobeko.modelstatsviewer.editor.ui.dynamics
{
	/// <summary>
	/// Constraintの集計・Sources表示と、祖先方向のConstraint検知警告を行うセクション
	/// </summary>
	public class ConstraintDrawer : IModelStatsDrawer
	{
		public int Priority => 60;
		public string SectionId => "Constraint";
		public string SectionNameKey => "Prefs.Section.Constraint";

		private const string FoldKey = "msv_constraint_fold";

		public void OnGUI(GameObject target, NodeStats currentStats, NodeStats rootStats)
		{
			var cur = currentStats.GetAddonData<ConstraintAddonData>();
			var root = rootStats.GetAddonData<ConstraintAddonData>();

			if (cur.HasConstraintAncestor)
			{
				EditorGUILayout.HelpBox(Localization.Get("Constraint.AncestorWarning"), MessageType.Warning);
			}

			if (root.ConstraintCount == 0) return;

			bool isFolded = EditorPrefs.GetBool(FoldKey, false);
			EditorGUI.indentLevel++;
			bool nextFolded = EditorGUILayout.Foldout(isFolded,
				$"{Localization.Get("Constraint.Title")} ({cur.ConstraintCount:N0} / {root.ConstraintCount:N0})", true);
			EditorGUI.indentLevel--;

			if (nextFolded != isFolded) EditorPrefs.SetBool(FoldKey, nextFolded);
			if (!nextFolded) return;

			using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
			{
				foreach (var info in cur.Constraints)
				{
					if (info.Constraint != null) DrawConstraint(info);
				}
			}
		}

		private void DrawConstraint(ConstraintInfo info)
		{
			using (new EditorGUILayout.VerticalScope())
			{
				EditorGUILayout.ObjectField(info.Constraint, info.Constraint.GetType(), true);

				using (new EditorGUI.IndentLevelScope())
				{
					if (info.Sources.Count == 0)
					{
						EditorGUILayout.LabelField(Localization.Get("Constraint.NoSources"), EditorStyles.miniLabel);
						return;
					}

					foreach (var t in info.Sources)
					{
						if (t != null) EditorGUILayout.ObjectField(t, typeof(Transform), true);
					}
				}
			}
		}
	}
}
