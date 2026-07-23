using UnityEditor;
using UnityEngine;
using net.bekobeko.modelstatsviewer.editor.core;
using net.bekobeko.modelstatsviewer.editor.localization;

namespace net.bekobeko.modelstatsviewer.editor.ui.material
{
	/// <summary>
	/// シェーダーとプロパティ値が完全一致するのに別インスタンスになっているマテリアル（アバター全体）を表示するセクション。
	/// 検出処理自体は`ModelStatsEngine`がキャッシュ計算時に1回だけ行うため、ここでは結果を読むだけ。
	/// </summary>
	public class DuplicateMaterialDrawer : IModelStatsDrawer
	{
		public int Priority => 11;
		public string SectionId => "DuplicateMaterial";
		public string SectionNameKey => "Prefs.Section.DuplicateMaterial";

		private const string FoldKey = "msv_dup_mat_fold";

		public void OnGUI(GameObject target, NodeStats currentStats, NodeStats rootStats)
		{
			var groups = rootStats.GetAddonData<DuplicateMaterialAddonData>().Groups;
			if (groups.Count == 0) return;

			bool isFolded = EditorPrefs.GetBool(FoldKey, false);
			EditorGUI.indentLevel++;
			bool nextFolded = EditorGUILayout.Foldout(isFolded, $"{Localization.Get("DupMat.Title")} ({groups.Count})", true);
			EditorGUI.indentLevel--;

			if (nextFolded != isFolded) EditorPrefs.SetBool(FoldKey, nextFolded);
			if (!nextFolded) return;

			using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
			{
				foreach (var group in groups)
				{
					EditorGUILayout.LabelField($"{group[0].shader.name} ({group.Count})", EditorStyles.boldLabel);
					using (new EditorGUI.IndentLevelScope())
					{
						foreach (var mat in group)
						{
							EditorGUILayout.ObjectField(mat, typeof(Material), false);
						}
					}
				}
			}
		}
	}
}
