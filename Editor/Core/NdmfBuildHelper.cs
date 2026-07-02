#if HAS_NDMF
using System;
using nadena.dev.ndmf;
using UnityEngine;

namespace net.bekobeko.modelstatsviewer.editor.core
{
	public static class NdmfBuildHelper
	{
		public static void ExecuteBuildAndCompare(GameObject avatarRoot)
		{
			if (avatarRoot == null)
			{
				Debug.LogError("[ModelStats][NDMF] Avatar root is null");
				return;
			}

			GameObject processedAvatar = null;
			try
			{
				// 1. ビルド前の統計をキャッシュから取得
				Debug.Log("[ModelStats][NDMF] Step 1: Getting pre-build stats from cache...");
				ModelStatsEngine.Calculate(avatarRoot);
				var preStats = ModelStatsEngine.GetCurrentStats(avatarRoot);
				if (preStats == null)
				{
					Debug.LogError("[ModelStats][NDMF] Pre-build stats is null");
					return;
				}

				var preVertices = preStats.Vertices.Default;
				var preTriangles = preStats.Triangles.Default;
				var preVram = preStats.VramUsage.Default;
				var preMaterials = preStats.SharedMaterials.Count;
				var preTextures = preStats.SharedTextures.Count;
				Debug.Log($"[ModelStats][NDMF] Pre-build: V={preVertices}, T={preTriangles}");

				// 2. NDMFのAvatarProcessor.ManualProcessAvatarを実行
				Debug.Log("[ModelStats][NDMF] Step 2: Running NDMF AvatarProcessor.ManualProcessAvatar...");
				processedAvatar = AvatarProcessor.ManualProcessAvatar(avatarRoot, null);

				if (processedAvatar == null)
				{
					Debug.LogError("[ModelStats][NDMF] ManualProcessAvatar returned null.");
					return;
				}

				Debug.Log("[ModelStats][NDMF] NDMF processing completed.");

				// 3. ビルド後の統計を取得
				Debug.Log("[ModelStats][NDMF] Step 3: Capturing post-build stats...");
				ModelStatsEngine.Calculate(processedAvatar);
				var postStats = ModelStatsEngine.GetCurrentStats(processedAvatar);
				Debug.Log($"[ModelStats][NDMF] Post-build: V={postStats?.Vertices.Default ?? 0}, T={postStats?.Triangles.Default ?? 0}");

				// 4. 差分を計算
				if (postStats != null)
				{
					var diff = new BuildDiffData
					{
						hasData = true,
						buildFingerprint = DirtyCheckUtility.ComputeFingerprint(avatarRoot),
						preBuildVertices = preVertices,
						preBuildTriangles = preTriangles,
						preBuildVram = preVram,
						preBuildMaterialCount = preMaterials,
						preBuildTextureCount = preTextures,
						postBuildVertices = postStats.Vertices.Default,
						postBuildTriangles = postStats.Triangles.Default,
						postBuildVram = postStats.VramUsage.Default,
						postBuildMaterialCount = postStats.SharedMaterials.Count,
						postBuildTextureCount = postStats.SharedTextures.Count,
					};

					diff.verticesDelta = diff.postBuildVertices - diff.preBuildVertices;
					diff.trianglesDelta = diff.postBuildTriangles - diff.preBuildTriangles;
					diff.vramDelta = diff.postBuildVram - diff.preBuildVram;
					diff.materialCountDelta = diff.postBuildMaterialCount - diff.preBuildMaterialCount;
					diff.textureCountDelta = diff.postBuildTextureCount - diff.preBuildTextureCount;

					// VRChat公式のPerformance Rank判定も、ビルド前後それぞれ・PC/Quest両基準で計算しておく
					// (processedAvatarはfinally句で破棄されるため、ここで先に計算を済ませる)
					// PC基準はDownloadSizeCollectorが直前のCalculate呼び出しで既に計算済みのため、あれば再利用する
					// (avatarRoot/processedAvatarがVRCAvatarDescriptorそのものでない場合は未計算のためnullとなり、フォールバックで計算する)
					diff.preBuildPerfStatsPC = preStats.GetAddonData<DownloadSizeAddonData>().PcStats
						?? PerformanceRankUtility.Calculate(avatarRoot, false);
					diff.preBuildPerfStatsQuest = PerformanceRankUtility.Calculate(avatarRoot, true);
					diff.postBuildPerfStatsPC = postStats.GetAddonData<DownloadSizeAddonData>().PcStats
						?? PerformanceRankUtility.Calculate(processedAvatar, false);
					diff.postBuildPerfStatsQuest = PerformanceRankUtility.Calculate(processedAvatar, true);

					Debug.Log($"[ModelStats][NDMF] Diff: V{diff.verticesDelta:+#;-#;0}, T{diff.trianglesDelta:+#;-#;0}, hasChanges={diff.hasChanges}");

					// 5. 差分をModelStatsEngineに保存
					ModelStatsEngine.SetBuildDiff(avatarRoot, diff);
					Debug.Log($"[ModelStats][NDMF] Diff saved via SetBuildDiff");
				}
			}
			catch (Exception e)
			{
				Debug.LogError($"[ModelStats][NDMF] Build and compare failed: {e.Message}\n{e.StackTrace}");
			}
			finally
			{
				if (processedAvatar != null)
				{
					UnityEngine.Object.DestroyImmediate(processedAvatar);
					Debug.Log("[ModelStats][NDMF] Processed avatar destroyed.");
				}
			}
		}
	}
}
#endif
