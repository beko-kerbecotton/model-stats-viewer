using System.Collections.Generic;
using UnityEngine;
using net.bekobeko.modelstatsviewer.editor.core;

namespace net.bekobeko.modelstatsviewer.editor.collectors
{
	/// <summary>
	/// NDMF/AAO等の非破壊改変ワークフローとの相性に関わる、アセットのインポート設定上の注意点を保持する
	/// </summary>
	public class AssetHealthAddonData : IAddonData
	{
		/// <summary>Read/Writeが無効なメッシュ（非破壊改変ツールのビルド時処理でメッシュを読めなくなるため有効を推奨）</summary>
		public readonly HashSet<Mesh> ReadWriteDisabledMeshes = new HashSet<Mesh>();

		/// <summary>Read/Writeが無効なテクスチャ（テクスチャ合成系ツールがビルド時に読めなくなるため有効を推奨）</summary>
		public readonly HashSet<Texture> ReadWriteDisabledTextures = new HashSet<Texture>();

		/// <summary>Mipmap Streamingが無効なテクスチャ（VRAM使用量最適化のため有効を推奨）</summary>
		public readonly HashSet<Texture> MipmapStreamingDisabledTextures = new HashSet<Texture>();

		/// <summary>BlendShape Normalsが"Calculate"になっているメッシュ（ビルド時間増加・シェーディング崩れの原因になりやすい）</summary>
		public readonly HashSet<Mesh> BlendShapeNormalsCalculateMeshes = new HashSet<Mesh>();

		/// <summary>Missing Script（削除されたスクリプトの空参照）を持つGameObject</summary>
		public readonly HashSet<GameObject> ObjectsWithMissingScripts = new HashSet<GameObject>();

		/// <summary>マテリアルスロットにnull(未設定)が含まれるRenderer</summary>
		public readonly HashSet<Renderer> RenderersWithMissingMaterialSlots = new HashSet<Renderer>();

		public void Merge(IAddonData other)
		{
			if (!(other is AssetHealthAddonData o)) return;

			ReadWriteDisabledMeshes.UnionWith(o.ReadWriteDisabledMeshes);
			ReadWriteDisabledTextures.UnionWith(o.ReadWriteDisabledTextures);
			MipmapStreamingDisabledTextures.UnionWith(o.MipmapStreamingDisabledTextures);
			BlendShapeNormalsCalculateMeshes.UnionWith(o.BlendShapeNormalsCalculateMeshes);
			ObjectsWithMissingScripts.UnionWith(o.ObjectsWithMissingScripts);
			RenderersWithMissingMaterialSlots.UnionWith(o.RenderersWithMissingMaterialSlots);
		}
	}
}
