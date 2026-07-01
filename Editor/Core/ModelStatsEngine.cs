using System;
using System.Collections.Generic;
using System.Linq;
using System.Diagnostics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

namespace net.bekobeko.modelstatsviewer.editor.core
{
	/// <summary>
	/// アバターモデルの統計データを解析・集計するエンジン
	/// </summary>
	[InitializeOnLoad]
	public static class ModelStatsEngine
	{
		private static List<IModelStatCollector> _collectors;
		private static List<IStatModifier> _modifiers;

		private static int _globalVersion;
		private static RootCache _cache;

		/// <summary>
		/// ビルド前後の差分データ（GameObjectのInstanceIDをキーとする）
		/// </summary>
		private static Dictionary<int, BuildDiffData> _buildDiffs = new Dictionary<int, BuildDiffData>();

		/// <summary>
		/// 静的コンストラクタ。ドメインリロード時にキャッシュをクリアする
		/// </summary>
		static ModelStatsEngine()
		{
			EditorApplication.hierarchyChanged += OnHierarchyChanged;
			EditorSceneManager.sceneOpened += OnSceneOpened;
			ClearCache();
		}

		/// <summary>
		/// キャッシュをクリアする
		/// </summary>
		public static void ClearCache()
		{
			_cache = null;
			_collectors = null;
			_modifiers = null;
			_globalVersion = 0;
			_buildDiffs.Clear();
		}

		private static void OnHierarchyChanged()
		{
			_cache = null;
		}

		private static void OnSceneOpened(UnityEngine.SceneManagement.Scene scene, OpenSceneMode mode)
		{
			ClearCache();
		}

		private static void Initialize()
		{
			if (_collectors != null) return;
			var types = AppDomain.CurrentDomain.GetAssemblies()
				.SelectMany(s => s.GetTypes())
				.Where(p => !p.IsInterface && !p.IsAbstract);

			_collectors = types.Where(t => typeof(IModelStatCollector).IsAssignableFrom(t))
				.Select(t => (IModelStatCollector)Activator.CreateInstance(t)).OrderBy(c => c.Priority).ToList();
			_modifiers = types.Where(t => typeof(IStatModifier).IsAssignableFrom(t))
				.Select(t => (IStatModifier)Activator.CreateInstance(t)).OrderBy(m => m.Priority).ToList();
		}

		public static void Calculate(GameObject root)
		{
			if (root == null)
			{
				_cache = null;
				return;
			}
			Initialize();

			var sw = Stopwatch.StartNew();
			var cache = new RootCache
			{
				RootTag = root.name,
				RootInstanceId = root.GetInstanceID(),
				Version = ++_globalVersion,
			};

			TraverseAndCollect(root, cache.NodeMap, false);
			AggregateAndCalculateVram(root, cache.NodeMap);
			ApplyFinalModifiers(cache.NodeMap);

			sw.Stop();
			cache.CalculationTimeMs = sw.Elapsed.TotalMilliseconds;

			_cache = cache;
		}

		/// <summary>
		/// キャッシュが有効であればそれを返し、なければ再計算する
		/// UI層からの呼び出しをエンジン層に集約する
		/// </summary>
		public static void GetOrCalculate(GameObject root)
		{
			if (root == null)
			{
				_cache = null;
				return;
			}
			// キャッシュヒット条件: キャッシュが存在し、ルートのInstanceIDが一致すること
			// (名前の一致で判定すると、別々のアバターが偶然同名の場合に誤って古いキャッシュを使い回してしまう)
			if (_cache != null && _cache.RootInstanceId == root.GetInstanceID())
			{
				return;
			}
			Calculate(root);
		}


		private static void TraverseAndCollect(GameObject go, Dictionary<int, NodeStats> map, bool parentIsEditorOnly)
		{
			var stats = new NodeStats();

			stats.IsAvatarRoot = go.GetComponent<VRCAvatarDescriptor>() != null;

			stats.IsEditorOnly = parentIsEditorOnly || go.CompareTag("EditorOnly");

			foreach (var collector in _collectors) collector.ProcessNode(go, stats);
			map[go.GetInstanceID()] = stats;

			foreach (Transform child in go.transform)
			{
				TraverseAndCollect(child.gameObject, map, stats.IsEditorOnly);
			}
		}

		private static void AggregateAndCalculateVram(GameObject go, Dictionary<int, NodeStats> map)
		{
			var stats = map[go.GetInstanceID()];

			foreach (Transform child in go.transform)
			{
				AggregateAndCalculateVram(child.gameObject, map);
				var childStats = map[child.gameObject.GetInstanceID()];

				if (!stats.IsEditorOnly && childStats.IsEditorOnly) continue;

				stats.Merge(childStats);
			}

			long totalVram = 0;
			foreach (var tex in stats.SharedTextures) totalVram += ModelStatsUtility.GetStorageMemorySize(tex);
			stats.VramUsage.Default = totalVram;
		}

		private static void ApplyFinalModifiers(Dictionary<int, NodeStats> map)
		{
			foreach (var stats in map.Values)
			{
				if (stats.IsEditorOnly)
				{
					stats.Vertices.Default = 0;
					stats.Triangles.Default = 0;
					stats.VramUsage.Default = 0;

					stats.Vertices.Modified = 0;
					stats.Triangles.Modified = 0;
					stats.VramUsage.Modified = 0;
					continue;
				}

				stats.Vertices.Modified = stats.Vertices.Default;
				stats.Triangles.Modified = stats.Triangles.Default;
				stats.VramUsage.Modified = stats.VramUsage.Default;

				foreach (var modifier in _modifiers)
				{
					modifier.ApplyModification(stats);
				}
			}
		}

		public static NodeStats GetCurrentStats(GameObject go)
		{
			if (_cache == null || _cache.NodeMap == null) return null;
			return _cache.NodeMap.TryGetValue(go.GetInstanceID(), out var stats) ? stats : null;
		}

		public static NodeStats FindAvatarRoot(GameObject go)
		{
			if (go == null) return null;
			if (_cache == null || _cache.NodeMap == null) return null;

			var current = go;
			while (current != null)
			{
				if (_cache.NodeMap.TryGetValue(current.GetInstanceID(), out var stats))
				{
					if (stats.IsAvatarRoot) return stats;
				}
				var parent = current.transform.parent;
				if (parent == null) break;
				current = parent.gameObject;
			}
			return null;
		}

		public static long GetCacheVersion()
		{
			return _cache?.Version ?? 0;
		}

		public static double GetCalculationTimeMs()
		{
			return _cache?.CalculationTimeMs ?? 0;
		}

		/// <summary>
		/// ビルド差分データを設定する
		/// </summary>
		public static void SetBuildDiff(GameObject target, BuildDiffData diff)
		{
			if (target == null || diff == null) return;
			_buildDiffs[target.GetInstanceID()] = diff;
			UnityEngine.Debug.Log($"[ModelStats] BuildDiff set for {target.name} (InstanceID: {target.GetInstanceID()})");
		}

		/// <summary>
		/// ビルド差分データを取得する
		/// </summary>
		public static BuildDiffData GetBuildDiff(GameObject target)
		{
			if (target == null) return null;
			_buildDiffs.TryGetValue(target.GetInstanceID(), out var diff);
			return diff;
		}
	}
}
