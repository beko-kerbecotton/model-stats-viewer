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

		/// <summary>Read/Writeが有効なテクスチャ（CPU側にも複製を保持しメモリを余分に消費するため、通常は無効が推奨）</summary>
		public readonly HashSet<Texture> ReadWriteEnabledTextures = new HashSet<Texture>();

		/// <summary>Mipmap Streamingが無効なテクスチャ（VRAM使用量最適化のため有効を推奨）</summary>
		public readonly HashSet<Texture> MipmapStreamingDisabledTextures = new HashSet<Texture>();

		/// <summary>BlendShape Normalsが"Calculate"になっているメッシュ（ビルド時間増加・シェーディング崩れの原因になりやすい）</summary>
		public readonly HashSet<Mesh> BlendShapeNormalsCalculateMeshes = new HashSet<Mesh>();

		/// <summary>Missing Script（削除されたスクリプトの空参照）を持つGameObject</summary>
		public readonly HashSet<GameObject> ObjectsWithMissingScripts = new HashSet<GameObject>();

		/// <summary>マテリアルスロットにnull(未設定)が含まれるRenderer</summary>
		public readonly HashSet<Renderer> RenderersWithMissingMaterialSlots = new HashSet<Renderer>();

		/// <summary>シェーダーが欠落している(null、またはビルトインのエラーシェーダーになっている)マテリアル</summary>
		public readonly HashSet<Material> MaterialsWithMissingShader = new HashSet<Material>();

		public void Merge(IAddonData other)
		{
			if (!(other is AssetHealthAddonData o)) return;

			ReadWriteDisabledMeshes.UnionWith(o.ReadWriteDisabledMeshes);
			ReadWriteEnabledTextures.UnionWith(o.ReadWriteEnabledTextures);
			MipmapStreamingDisabledTextures.UnionWith(o.MipmapStreamingDisabledTextures);
			BlendShapeNormalsCalculateMeshes.UnionWith(o.BlendShapeNormalsCalculateMeshes);
			ObjectsWithMissingScripts.UnionWith(o.ObjectsWithMissingScripts);
			RenderersWithMissingMaterialSlots.UnionWith(o.RenderersWithMissingMaterialSlots);
			MaterialsWithMissingShader.UnionWith(o.MaterialsWithMissingShader);
		}
	}
}
