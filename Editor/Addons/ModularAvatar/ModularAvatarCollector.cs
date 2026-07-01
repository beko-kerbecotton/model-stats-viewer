#if HAS_MODULAR_AVATAR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using net.bekobeko.modelstatsviewer.editor.core;
using nadena.dev.modular_avatar.core;

namespace net.bekobeko.modelstatsviewer.editor.addons.modularavatar
{
	public class ModularAvatarCollector : IModelStatCollector
	{
		public int Priority => 10;
		public void ProcessNode(GameObject go, NodeStats stats)
		{
			ProcessMaterialSetter(go, stats);
			ProcessMaterialSwap(go, stats);
			ProcessMergeAnimator(go, stats);
		}

#if MA_MATERIAL_SETTER
		private void ProcessMaterialSetter(GameObject go, NodeStats stats)
		{
			if (go.TryGetComponent<ModularAvatarMaterialSetter>(out var setter))
			{
				for (int i = 0; i < setter.Objects.Count; i++)
				{
					var mat = setter.Objects[i].Material;
					if (mat == null) continue;
					stats.Inventory.Register(mat, new ResourceContext(setter, $"Objects[{i}].Material", MAResourceSources.ModularAvatar));
					stats.SharedMaterials.Add(mat);
				}
			}
		}
#endif

#if MA_MATERIAL_SWAP
		private void ProcessMaterialSwap(GameObject go, NodeStats stats)
		{
			if (go.TryGetComponent<ModularAvatarMaterialSwap>(out var swap))
			{
				for (int i = 0; i < swap.Swaps.Count; i++)
				{
					var mat = swap.Swaps[i].To;
					if (mat == null) continue;
					stats.Inventory.Register(mat, new ResourceContext(swap, $"Swaps[{i}].to", MAResourceSources.ModularAvatar));
					stats.SharedMaterials.Add(mat);
				}
			}
		}
#endif

		private void ProcessMergeAnimator(GameObject go, NodeStats stats)
		{
			if (go.TryGetComponent<ModularAvatarMergeAnimator>(out var merge))
			{
				if (merge.animator != null)
				{
					foreach (var clip in merge.animator.animationClips)
					{
						if (clip == null) continue;
						ScanClipForMA(clip, merge, stats);
					}
				}
			}
		}

		private void ScanClipForMA(AnimationClip clip, Object owner, NodeStats stats)
		{
			var bindings = AnimationUtility.GetObjectReferenceCurveBindings(clip);
			foreach (var binding in bindings)
			{
				var keyframes = AnimationUtility.GetObjectReferenceCurve(clip, binding);
				if (keyframes == null) continue;
				foreach (var frame in keyframes)
				{
					if (frame.value is Material mat)
					{
						stats.Inventory.Register(mat, new ResourceContext(owner, $"Clip:{clip.name} Prop:{binding.propertyName}", MAResourceSources.ModularAvatar));
						stats.SharedMaterials.Add(mat);
					}
					else if (frame.value is Texture tex)
					{
						stats.Inventory.Register(tex, new ResourceContext(owner, $"Clip:{clip.name} Prop:{binding.propertyName}", MAResourceSources.ModularAvatar));
						stats.SharedTextures.Add(tex);
					}
				}
			}
		}
	}
}
#endif