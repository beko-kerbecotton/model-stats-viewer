using System.Collections.Generic;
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

		/// <summary>
		/// アバタールート(シーン階層上の物理ルート)のInstanceIDをキーとした、アバターごとのキャッシュ。
		/// 複数アバターを行き来しても、それぞれ独立にキャッシュを保持し再計算を避けられる。
		/// </summary>
		private static readonly Dictionary<int, RootCache> _caches = new Dictionary<int, RootCache>();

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
			_caches.Clear();
			_collectors = null;
			_modifiers = null;
			_globalVersion = 0;
			_buildDiffs.Clear();
		}

		private static void OnHierarchyChanged()
		{
			// どのアバターに影響する変更かを判別するのは難しいため、安全側に倒して全キャッシュを破棄する
			_caches.Clear();
		}

		private static void OnSceneOpened(UnityEngine.SceneManagement.Scene scene, OpenSceneMode mode)
		{
			ClearCache();
		}

		private static void Initialize()
		{
			if (_collectors != null) return;

			_collectors = PluginDiscovery.FindAndCreate<IModelStatCollector>(c => c.Priority);
			_modifiers = PluginDiscovery.FindAndCreate<IStatModifier>(m => m.Priority);
		}

		public static void Calculate(GameObject root)
		{
			if (root == null) return;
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
			DetectDuplicateMaterials(cache.NodeMap);

			sw.Stop();
			cache.CalculationTimeMs = sw.Elapsed.TotalMilliseconds;

			_caches[root.GetInstanceID()] = cache;
		}

		/// <summary>
		/// 指定したルートのキャッシュが有効であればそのまま使い、なければ再計算する。
		/// UI層からの呼び出しをエンジン層に集約する
		/// </summary>
		public static void GetOrCalculate(GameObject root)
		{
			if (root == null) return;
			if (_caches.ContainsKey(root.GetInstanceID())) return;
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

		/// <summary>
		/// アバタールートに対してのみ、マージ済みの最終`SharedMaterials`から重複マテリアルインスタンスを検出する。
		/// アニメーション/Modular Avatar経由の参照も含めた最終集合が必要なため、Collectorではなくマージ完了後のこの段階で行う。
		/// </summary>
		private static void DetectDuplicateMaterials(Dictionary<int, NodeStats> map)
		{
			foreach (var stats in map.Values)
			{
				if (!stats.IsAvatarRoot) continue;

				var data = stats.GetAddonData<DuplicateMaterialAddonData>();
				data.Groups.Clear();
				data.Groups.AddRange(MaterialEquivalence.GroupDuplicates(stats.SharedMaterials));
			}
		}

		public static NodeStats GetCurrentStats(GameObject go)
		{
			if (go == null) return null;
			var cache = GetCacheForObject(go);
			if (cache == null) return null;
			return cache.NodeMap.TryGetValue(go.GetInstanceID(), out var stats) ? stats : null;
		}

		public static NodeStats FindAvatarRoot(GameObject go)
		{
			if (go == null) return null;
			var cache = GetCacheForObject(go);
			if (cache == null) return null;

			var current = go;
			while (current != null)
			{
				if (cache.NodeMap.TryGetValue(current.GetInstanceID(), out var stats))
				{
					if (stats.IsAvatarRoot) return stats;
				}
				var parent = current.transform.parent;
				if (parent == null) break;
				current = parent.gameObject;
			}
			return null;
		}

		/// <summary>
		/// 指定したGameObjectのシーン階層上のルート(transform.root)に対応するキャッシュを取得する。
		/// キャッシュはこの値をキーとして保存されているため、Calculate/GetOrCalculate時と同じ基準で引く。
		/// </summary>
		private static RootCache GetCacheForObject(GameObject go)
		{
			var rootId = go.transform.root.gameObject.GetInstanceID();
			return _caches.TryGetValue(rootId, out var cache) ? cache : null;
		}

		public static long GetCacheVersion(GameObject root)
		{
			if (root == null) return 0;
			return _caches.TryGetValue(root.GetInstanceID(), out var cache) ? cache.Version : 0;
		}

		public static double GetCalculationTimeMs(GameObject root)
		{
			if (root == null) return 0;
			return _caches.TryGetValue(root.GetInstanceID(), out var cache) ? cache.CalculationTimeMs : 0;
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
