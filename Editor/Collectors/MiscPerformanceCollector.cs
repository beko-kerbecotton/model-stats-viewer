using UnityEngine;
using net.bekobeko.modelstatsviewer.editor.core;

namespace net.bekobeko.modelstatsviewer.editor.collectors
{
	/// <summary>
	/// VRChat公式Performance Rankのうち、専用UIを持たない項目（Light/Particle/Cloth等）をカウントするコレクター
	/// </summary>
	public class MiscPerformanceCollector : IModelStatCollector
	{
		public int Priority => 0;

		public void ProcessNode(GameObject go, NodeStats stats)
		{
			var data = stats.GetAddonData<MiscPerformanceAddonData>();

			if (go.TryGetComponent<SkinnedMeshRenderer>(out var smr))
			{
				if (smr.enabled)
				{
					data.SkinnedMeshCount++;
					data.BoneCount += smr.bones?.Length ?? 0;
				}
			}
			else if (go.TryGetComponent<MeshRenderer>(out var mr))
			{
				if (mr.enabled) data.MeshCount++;
			}

			if (go.TryGetComponent<Animator>(out var animator) && animator.enabled)
			{
				data.AnimatorCount++;
			}

			if (go.TryGetComponent<Light>(out var light) && light.enabled)
			{
				data.LightCount++;
			}

			if (go.TryGetComponent<ParticleSystem>(out var ps))
			{
				data.ParticleSystemCount++;
				data.ParticleMaxParticlesTotal += ps.main.maxParticles;
				data.ParticleTrailsEnabled |= ps.trails.enabled;
				data.ParticleCollisionEnabled |= ps.collision.enabled;

				if (go.TryGetComponent<ParticleSystemRenderer>(out var psr)
					&& psr.renderMode == ParticleSystemRenderMode.Mesh
					&& psr.mesh != null)
				{
					int polyCount = psr.mesh.triangles.Length / 3;
					data.ParticleMaxMeshPolyCount = Mathf.Max(data.ParticleMaxMeshPolyCount, polyCount);
				}
			}

			if (go.TryGetComponent<TrailRenderer>(out _)) data.TrailRendererCount++;
			if (go.TryGetComponent<LineRenderer>(out _)) data.LineRendererCount++;

			if (go.TryGetComponent<Cloth>(out var cloth))
			{
				data.ClothCount++;
				data.ClothMaxVertices = Mathf.Max(data.ClothMaxVertices, cloth.vertices?.Length ?? 0);
			}

			if (go.TryGetComponent<Collider>(out _)) data.PhysicsColliderCount++;
			if (go.TryGetComponent<Rigidbody>(out _)) data.PhysicsRigidbodyCount++;
			if (go.TryGetComponent<AudioSource>(out _)) data.AudioSourceCount++;
		}
	}
}
