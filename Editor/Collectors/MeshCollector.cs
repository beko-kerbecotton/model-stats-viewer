using UnityEngine;
using UnityEditor;
using net.bekobeko.modelstatsviewer.editor.core;

namespace net.bekobeko.modelstatsviewer.editor.collectors
{
	/// <summary>
	/// MeshRenderer/SkinnedMeshRendererから頂点・ポリゴン・マテリアル情報を収集するコレクター
	/// </summary>
	public class MeshCollector : IModelStatCollector
	{
		public int Priority => 0;

		public void ProcessNode(GameObject go, NodeStats stats)
		{
			// SkinnedMeshRendererのチェック
			if (go.TryGetComponent<SkinnedMeshRenderer>(out var smr))
			{
				ProcessRenderer(smr, go, stats);
			}
			// MeshRendererのチェック
			else if (go.TryGetComponent<MeshRenderer>(out var renderer))
			{
				ProcessRenderer(renderer, go, stats);
			}
		}

		private void ProcessRenderer(Renderer renderer, GameObject go, NodeStats stats)
		{
			if (renderer == null || !renderer.enabled) return;

			// メッシュ情報の収集
			if (renderer is SkinnedMeshRenderer smr)
			{
				var mesh = smr.sharedMesh;
				if (mesh != null)
				{
					stats.Vertices.Default += mesh.vertexCount;
					stats.Triangles.Default += mesh.triangles.Length / 3;
				}
			}
			else if (go.TryGetComponent<MeshFilter>(out var filter))
			{
				var mesh = filter.sharedMesh;
				if (mesh != null)
				{
					stats.Vertices.Default += mesh.vertexCount;
					stats.Triangles.Default += mesh.triangles.Length / 3;
				}
			}

			// マテリアル情報の収集
			var mats = renderer.sharedMaterials;
			for (int i = 0; i < mats.Length; i++)
			{
				var mat = mats[i];
				if (mat == null) continue;

				var ctx = new ResourceContext(
					renderer,
					$"m_Materials.Array.data[{i}]",
					ResourceSource.Static
				);

				stats.SharedMaterials.Add(mat);
				stats.Inventory.Register(mat, ctx);
			}
		}
	}
}