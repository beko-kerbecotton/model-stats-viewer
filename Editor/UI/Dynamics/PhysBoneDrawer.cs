using UnityEditor;
using UnityEngine;
using VRC.Dynamics;
using VRC.SDK3.Dynamics.PhysBone.Components;
using net.bekobeko.modelstatsviewer.editor.core;
using net.bekobeko.modelstatsviewer.editor.collectors;
using net.bekobeko.modelstatsviewer.editor.localization;
using net.bekobeko.modelstatsviewer.editor.ui.material;

namespace net.bekobeko.modelstatsviewer.editor.ui.dynamics
{
	/// <summary>
	/// PhysBone / PhysBoneColliderの集計と、コライダーへのジャンプ表示を行うセクション
	/// </summary>
	public class PhysBoneDrawer : IModelStatsDrawer
	{
		public int Priority => 50;
		public string SectionId => "PhysBone";
		public string SectionNameKey => "Prefs.Section.PhysBone";

		private const string FoldKey = "msv_physbone_fold";
		private static readonly MaterialItemDrawer MaterialDrawer = new MaterialItemDrawer();

		public void OnGUI(GameObject target, NodeStats currentStats, NodeStats rootStats)
		{
			var cur = currentStats.GetAddonData<PhysBoneAddonData>();
			var root = rootStats.GetAddonData<PhysBoneAddonData>();

			if (root.ComponentCount == 0 && root.ColliderComponentCount == 0) return;

			bool isFolded = EditorPrefs.GetBool(FoldKey, false);
			EditorGUI.indentLevel++;
			bool nextFolded = EditorGUILayout.Foldout(isFolded,
				$"{Localization.Get("PhysBone.Title")} ({cur.ComponentCount:N0} / {root.ComponentCount:N0})", true);
			EditorGUI.indentLevel--;

			if (nextFolded != isFolded) EditorPrefs.SetBool(FoldKey, nextFolded);
			if (!nextFolded) return;

			using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
			{
				EditorGUILayout.LabelField(Localization.Get("PhysBone.ComponentCount"), $"{cur.ComponentCount:N0} / {root.ComponentCount:N0}");
				EditorGUILayout.LabelField(Localization.Get("PhysBone.AffectedTransforms"), $"{cur.AffectedTransformCount:N0} / {root.AffectedTransformCount:N0}");
				EditorGUILayout.LabelField(Localization.Get("PhysBone.ColliderCount"), $"{cur.ColliderComponentCount:N0} / {root.ColliderComponentCount:N0}");

				foreach (var bone in cur.Bones)
				{
					if (bone == null) continue;
					DrawBone(bone, rootStats);
				}
			}
		}

		private void DrawBone(VRCPhysBone bone, NodeStats rootStats)
		{
			string foldKey = $"msv_physbone_item_{bone.GetInstanceID()}";
			bool isFolded = EditorPrefs.GetBool(foldKey, false);

			using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
			{
				isFolded = EditorGUILayout.Foldout(isFolded, bone.gameObject.name, true);
				if (isFolded)
				{
					using (new EditorGUI.IndentLevelScope())
					{
						EditorGUILayout.ObjectField(Localization.Get("PhysBone.Self"), bone, typeof(VRCPhysBone), true);

						if (bone.colliders == null || bone.colliders.Count == 0)
						{
							EditorGUILayout.LabelField(Localization.Get("PhysBone.NoColliders"), EditorStyles.miniLabel);
						}
						else
						{
							foreach (var collider in bone.colliders)
							{
								if (collider == null) continue;
								DrawCollider(collider, rootStats);
							}
						}
					}
				}
			}
			EditorPrefs.SetBool(foldKey, isFolded);
		}

		private void DrawCollider(VRCPhysBoneColliderBase collider, NodeStats rootStats)
		{
			using (new EditorGUILayout.VerticalScope())
			{
				EditorGUILayout.ObjectField(collider, typeof(VRCPhysBoneColliderBase), true);

				var colliderStats = ModelStatsEngine.GetCurrentStats(collider.gameObject);
				if (colliderStats == null || colliderStats.SharedMaterials.Count == 0) return;

				using (new EditorGUI.IndentLevelScope())
				{
					foreach (var mat in colliderStats.SharedMaterials)
					{
						if (mat == null) continue;
						MaterialDrawer.DrawItem(mat, colliderStats, rootStats);
					}
				}
			}
		}
	}
}
