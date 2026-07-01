using System.Collections.Generic;
using VRC.SDK3.Dynamics.PhysBone.Components;
using net.bekobeko.modelstatsviewer.editor.core;

namespace net.bekobeko.modelstatsviewer.editor.collectors
{
	/// <summary>
	/// PhysBone/PhysBoneColliderの集計データ。ComponentCountがVRC公式Performance Rankの判定値。
	/// </summary>
	public class PhysBoneAddonData : IAddonData
	{
		/// <summary>PhysBoneコンポーネント数（公式Performance Rankの判定値。1コンポーネントで何本揺らしても1として数える）</summary>
		public int ComponentCount;

		/// <summary>PhysBoneが実際に影響するTransformの総数（負荷の実質的な目安）</summary>
		public int AffectedTransformCount;

		/// <summary>PhysBoneColliderコンポーネント数</summary>
		public int ColliderComponentCount;

		/// <summary>このサブツリーに含まれるPhysBone本体（コライダー参照のジャンプ表示用）</summary>
		public readonly List<VRCPhysBone> Bones = new List<VRCPhysBone>();

		public void Merge(IAddonData other)
		{
			if (!(other is PhysBoneAddonData o)) return;

			ComponentCount += o.ComponentCount;
			AffectedTransformCount += o.AffectedTransformCount;
			ColliderComponentCount += o.ColliderComponentCount;
			Bones.AddRange(o.Bones);
		}
	}
}
