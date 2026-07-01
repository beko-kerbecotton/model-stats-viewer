using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using net.bekobeko.modelstatsviewer.editor.core;

namespace net.bekobeko.modelstatsviewer.editor.collectors
{
	public class AnimationCollector : IModelStatCollector
	{
		public int Priority => 0;
		public void ProcessNode(GameObject go, NodeStats stats)
		{
			// 1. Animator コンポーネントの走査
			if (go.TryGetComponent<Animator>(out var animator))
			{
				var controller = animator.runtimeAnimatorController;
				if (controller != null)
				{
					// コントローラー内のすべてのクリップをスキャン
					foreach (var clip in controller.animationClips)
					{
						ScanClip(clip, stats);
					}
				}
			}

			// 2. 古い Animation コンポーネントの走査
			if (go.TryGetComponent<Animation>(out var animation))
			{
				foreach (AnimationState state in animation)
				{
					ScanClip(state.clip, stats);
				}
			}
		}

		private void ScanClip(AnimationClip clip, NodeStats stats)
		{
			if (clip == null) return;

			// クリップ内の「オブジェクト参照」カーブ（マテリアル差し替え等）を取得
			var objectBindings = AnimationUtility.GetObjectReferenceCurveBindings(clip);

			foreach (var binding in objectBindings)
			{
				// 全キーフレームの参照を走査
				var keyframes = AnimationUtility.GetObjectReferenceCurve(clip, binding);
				if (keyframes == null) continue;

				foreach (var frame in keyframes)
				{
					var referencedObj = frame.value;
					if (referencedObj == null) continue;

					// マテリアルまたはテクスチャの場合、インベントリに登録
					if (referencedObj is Material || referencedObj is Texture)
					{
						var ctx = new ResourceContext(
							clip,                // 誰が持っているか (AnimationClip)
							binding.propertyName, // どのプロパティか (m_Materials.Array.data[0]等)
							ResourceSource.Animation
						);

						stats.Inventory.Register(referencedObj, ctx);

						// 統計用のHashSetにも追加
						if (referencedObj is Material mat) stats.SharedMaterials.Add(mat);
						if (referencedObj is Texture tex) stats.SharedTextures.Add(tex);
					}
				}
			}
		}
	}
}