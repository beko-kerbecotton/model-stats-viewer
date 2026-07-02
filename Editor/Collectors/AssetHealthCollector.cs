using UnityEditor;
using UnityEngine;
using net.bekobeko.modelstatsviewer.editor.core;

namespace net.bekobeko.modelstatsviewer.editor.collectors
{
	/// <summary>
	/// NDMF/AAO等の非破壊改変ワークフローとの相性に関わるアセットのインポート設定を点検するコレクター。
	/// TextureAnalyzer(Priority:100)より後に実行し、当該ノードのSharedTexturesが確定してから判定する。
	/// </summary>
	public class AssetHealthCollector : IModelStatCollector
	{
		public int Priority => 150;

		public void ProcessNode(GameObject go, NodeStats stats)
		{
			var data = stats.GetAddonData<AssetHealthAddonData>();

			CheckMesh(go, data);
			CheckMissingScript(go, data);
			CheckMissingMaterialSlot(go, data);
			foreach (var mat in stats.SharedMaterials) CheckMissingShader(mat, data);
			foreach (var tex in stats.SharedTextures) CheckTexture(tex, data);
		}

		private void CheckMissingShader(Material mat, AssetHealthAddonData data)
		{
			if (mat == null) return;
			if (mat.shader == null || mat.shader.name == "Hidden/InternalErrorShader")
			{
				data.MaterialsWithMissingShader.Add(mat);
			}
		}

		private void CheckMissingScript(GameObject go, AssetHealthAddonData data)
		{
			foreach (var component in go.GetComponents<Component>())
			{
				if (component == null)
				{
					data.ObjectsWithMissingScripts.Add(go);
					return;
				}
			}
		}

		private void CheckMissingMaterialSlot(GameObject go, AssetHealthAddonData data)
		{
			if (!go.TryGetComponent<Renderer>(out var renderer)) return;

			foreach (var mat in renderer.sharedMaterials)
			{
				if (mat == null)
				{
					data.RenderersWithMissingMaterialSlots.Add(renderer);
					return;
				}
			}
		}

		private void CheckMesh(GameObject go, AssetHealthAddonData data)
		{
			Mesh mesh = null;
			if (go.TryGetComponent<SkinnedMeshRenderer>(out var smr)) mesh = smr.sharedMesh;
			else if (go.TryGetComponent<MeshFilter>(out var mf)) mesh = mf.sharedMesh;
			if (mesh == null) return;

			if (!mesh.isReadable) data.ReadWriteDisabledMeshes.Add(mesh);

			string path = AssetDatabase.GetAssetPath(mesh);
			if (string.IsNullOrEmpty(path)) return;

			if (mesh.blendShapeCount > 0 && AssetImporter.GetAtPath(path) is ModelImporter importer
				&& importer.importBlendShapeNormals == ModelImporterNormals.Calculate)
			{
				data.BlendShapeNormalsCalculateMeshes.Add(mesh);
			}
		}

		private void CheckTexture(Texture tex, AssetHealthAddonData data)
		{
			if (tex == null) return;
			string path = AssetDatabase.GetAssetPath(tex);
			if (string.IsNullOrEmpty(path)) return;
			if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) return;

			if (importer.isReadable) data.ReadWriteEnabledTextures.Add(tex);
			if (importer.mipmapEnabled && !importer.streamingMipmaps) data.MipmapStreamingDisabledTextures.Add(tex);
		}
	}
}
