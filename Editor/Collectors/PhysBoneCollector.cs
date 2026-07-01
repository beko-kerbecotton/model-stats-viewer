using System.Collections.Generic;
using UnityEngine;
using VRC.SDK3.Dynamics.PhysBone.Components;
using net.bekobeko.modelstatsviewer.editor.core;

namespace net.bekobeko.modelstatsviewer.editor.collectors
{
	/// <summary>
	/// PhysBone / PhysBoneColliderをカウントするコレクター
	/// </summary>
	public class PhysBoneCollector : IModelStatCollector
	{
		public int Priority => 0;

		public void ProcessNode(GameObject go, NodeStats stats)
		{
			var data = stats.GetAddonData<PhysBoneAddonData>();

			if (go.TryGetComponent<VRCPhysBone>(out var bone))
			{
				data.ComponentCount++;
				data.AffectedTransformCount += CountAffectedTransforms(bone);
				data.Bones.Add(bone);
			}

			if (go.TryGetComponent<VRCPhysBoneCollider>(out _))
			{
				data.ColliderComponentCount++;
			}
		}

		/// <summary>
		/// PhysBoneが実際に影響するTransform数を数える。rootTransform(未指定なら自身)から
		/// ignoreTransformsに指定された枝(とその配下)を除いて再帰的にカウントする。
		/// </summary>
		private static int CountAffectedTransforms(VRCPhysBone bone)
		{
			var root = bone.rootTransform != null ? bone.rootTransform : bone.transform;
			var ignore = new HashSet<Transform>(bone.ignoreTransforms ?? new List<Transform>());
			return CountChain(root, ignore);
		}

		private static int CountChain(Transform t, HashSet<Transform> ignore)
		{
			if (t == null || ignore.Contains(t)) return 0;

			int count = 1;
			foreach (Transform child in t) count += CountChain(child, ignore);
			return count;
		}
	}
}
