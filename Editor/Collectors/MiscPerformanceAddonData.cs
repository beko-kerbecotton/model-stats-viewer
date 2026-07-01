using System;
using net.bekobeko.modelstatsviewer.editor.core;

namespace net.bekobeko.modelstatsviewer.editor.collectors
{
	/// <summary>
	/// VRChat公式Performance Rankのうち、専用UIを持たない項目（Light/Particle/Cloth等）のカウントを保持する
	/// </summary>
	public class MiscPerformanceAddonData : IAddonData
	{
		public int SkinnedMeshCount;
		public int MeshCount;
		public int AnimatorCount;
		public int BoneCount;
		public int LightCount;

		public int ParticleSystemCount;
		public int ParticleMaxParticlesTotal;
		public int ParticleMaxMeshPolyCount;
		public bool ParticleTrailsEnabled;
		public bool ParticleCollisionEnabled;

		public int TrailRendererCount;
		public int LineRendererCount;

		public int ClothCount;
		public int ClothMaxVertices;

		public int PhysicsColliderCount;
		public int PhysicsRigidbodyCount;
		public int AudioSourceCount;

		public void Merge(IAddonData other)
		{
			if (!(other is MiscPerformanceAddonData o)) return;

			SkinnedMeshCount += o.SkinnedMeshCount;
			MeshCount += o.MeshCount;
			AnimatorCount += o.AnimatorCount;
			BoneCount += o.BoneCount;
			LightCount += o.LightCount;

			ParticleSystemCount += o.ParticleSystemCount;
			ParticleMaxParticlesTotal += o.ParticleMaxParticlesTotal;
			ParticleMaxMeshPolyCount = Math.Max(ParticleMaxMeshPolyCount, o.ParticleMaxMeshPolyCount);
			ParticleTrailsEnabled |= o.ParticleTrailsEnabled;
			ParticleCollisionEnabled |= o.ParticleCollisionEnabled;

			TrailRendererCount += o.TrailRendererCount;
			LineRendererCount += o.LineRendererCount;

			ClothCount += o.ClothCount;
			ClothMaxVertices = Math.Max(ClothMaxVertices, o.ClothMaxVertices);

			PhysicsColliderCount += o.PhysicsColliderCount;
			PhysicsRigidbodyCount += o.PhysicsRigidbodyCount;
			AudioSourceCount += o.AudioSourceCount;
		}
	}
}
