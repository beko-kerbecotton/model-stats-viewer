using UnityEngine;
using UnityEditor;
using net.bekobeko.modelstatsviewer.editor.core;

namespace net.bekobeko.modelstatsviewer.editor.collectors
{
	/// <summary>
	/// 共有マテリアルからテクスチャを抽出するコレクター
	/// MeshCollectorの後に実行される（Priority: 100）
	/// VRAM計算は AggregateAndCalculateVram に委譲する
	/// </summary>
	public class TextureAnalyzer : IModelStatCollector
	{
		public int Priority => 100;

		public void ProcessNode(GameObject go, NodeStats stats)
		{
			// 共有マテリアルからテクスチャを抽出
			foreach (var mat in stats.SharedMaterials)
			{
				if (mat == null) continue;

				var textures = ModelStatsUtility.GetTexturesFromMaterial(mat);
				foreach (var tex in textures)
				{
					if (tex == null) continue;

					// テクスチャをインベントリに登録
					var texCtx = new ResourceContext(
						mat,
						ModelStatsUtility.GetTexturePropertyName(mat, tex),
						ResourceSource.Static
					);
					stats.Inventory.Register(tex, texCtx);

					// テクスチャを共有セットに追加（VRAM計算は AggregateAndCalculateVram で実施）
					stats.SharedTextures.Add(tex);
				}
			}
		}
	}
}