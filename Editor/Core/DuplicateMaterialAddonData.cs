using System.Collections.Generic;
using UnityEngine;

namespace net.bekobeko.modelstatsviewer.editor.core
{
	/// <summary>
	/// アバター内で検出された重複マテリアルインスタンスのグループ一覧。
	/// アニメーションクリップやModular Avatar経由の参照も含む最終的な`SharedMaterials`が必要なため、
	/// 通常のCollectorではなく`ModelStatsEngine`のマージ完了後にアバタールートに対してのみ計算される。
	/// </summary>
	public class DuplicateMaterialAddonData : IAddonData
	{
		public readonly List<List<Material>> Groups = new List<List<Material>>();

		public void Merge(IAddonData other)
		{
			// アバタールート自身でのみ計算するため、子ノードからの合算は行わない
		}
	}
}
