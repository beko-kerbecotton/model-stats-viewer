using UnityEditor;
using UnityEngine;
using net.bekobeko.modelstatsviewer.editor.core;
using net.bekobeko.modelstatsviewer.editor.collectors;
using net.bekobeko.modelstatsviewer.editor.localization;

namespace net.bekobeko.modelstatsviewer.editor.ui.performance
{
	/// <summary>
	/// VRChat公式Performance Rankのうち、専用UIを持たない項目（Light/Particle/Cloth等）を表示するセクション
	/// </summary>
	public class MiscPerformanceDrawer : IModelStatsDrawer
	{
		public int Priority => 30;
		public string SectionId => "MiscPerformance";
		public string SectionNameKey => "Prefs.Section.MiscPerformance";

		private const string FoldKey = "msv_perf_fold";

		public void OnGUI(GameObject target, NodeStats currentStats, NodeStats rootStats)
		{
			var cur = currentStats.GetAddonData<MiscPerformanceAddonData>();
			var root = rootStats.GetAddonData<MiscPerformanceAddonData>();

			bool isFolded = EditorPrefs.GetBool(FoldKey, false);
			EditorGUI.indentLevel++;
			bool nextFolded = EditorGUILayout.Foldout(isFolded, Localization.Get("Perf.Title"), true);
			EditorGUI.indentLevel--;

			if (nextFolded != isFolded) EditorPrefs.SetBool(FoldKey, nextFolded);
			if (!nextFolded) return;

			using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
			{
				DrawLine(Localization.Get("Perf.SkinnedMesh"), cur.SkinnedMeshCount, root.SkinnedMeshCount);
				DrawLine(Localization.Get("Perf.Mesh"), cur.MeshCount, root.MeshCount);
				DrawLine(Localization.Get("Perf.Bone"), cur.BoneCount, root.BoneCount, Localization.Get("Perf.BoneTooltip"));
				DrawLine(Localization.Get("Perf.Animator"), cur.AnimatorCount, root.AnimatorCount);
				DrawLine(Localization.Get("Perf.Light"), cur.LightCount, root.LightCount);
				DrawLine(Localization.Get("Perf.ParticleSystem"), cur.ParticleSystemCount, root.ParticleSystemCount);
				DrawLine(Localization.Get("Perf.ParticleMaxTotal"), cur.ParticleMaxParticlesTotal, root.ParticleMaxParticlesTotal);
				DrawLine(Localization.Get("Perf.ParticleMaxMeshPoly"), cur.ParticleMaxMeshPolyCount, root.ParticleMaxMeshPolyCount);
				DrawFlag(Localization.Get("Perf.ParticleTrails"), cur.ParticleTrailsEnabled, root.ParticleTrailsEnabled);
				DrawFlag(Localization.Get("Perf.ParticleCollision"), cur.ParticleCollisionEnabled, root.ParticleCollisionEnabled);
				DrawLine(Localization.Get("Perf.TrailRenderer"), cur.TrailRendererCount, root.TrailRendererCount);
				DrawLine(Localization.Get("Perf.LineRenderer"), cur.LineRendererCount, root.LineRendererCount);
				DrawLine(Localization.Get("Perf.Cloth"), cur.ClothCount, root.ClothCount);
				DrawLine(Localization.Get("Perf.ClothMaxVertices"), cur.ClothMaxVertices, root.ClothMaxVertices);
				DrawLine(Localization.Get("Perf.PhysicsCollider"), cur.PhysicsColliderCount, root.PhysicsColliderCount);
				DrawLine(Localization.Get("Perf.Rigidbody"), cur.PhysicsRigidbodyCount, root.PhysicsRigidbodyCount);
				DrawLine(Localization.Get("Perf.AudioSource"), cur.AudioSourceCount, root.AudioSourceCount);
			}
		}

		private void DrawLine(string label, int cur, int rt, string tooltip = null)
		{
			var content = tooltip == null ? new GUIContent(label) : new GUIContent(label, tooltip);
			EditorGUILayout.LabelField(content, new GUIContent($"{cur:N0} / {rt:N0}"));
		}

		private void DrawFlag(string label, bool cur, bool rt)
		{
			EditorGUILayout.LabelField(label, $"{(cur ? "✓" : "-")} / {(rt ? "✓" : "-")}");
		}
	}
}
