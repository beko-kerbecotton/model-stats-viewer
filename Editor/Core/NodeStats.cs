using System;
using System.Collections.Generic;
using UnityEngine;

namespace net.bekobeko.modelstatsviewer.editor.core
{
	/// <summary>
	/// 階層構造の各ノードの統計データを保持するクラス
	/// </summary>
	public class NodeStats
	{
		public bool IsAvatarRoot { get; set; }

		public readonly HashSet<Material> SharedMaterials = new HashSet<Material>();
		public readonly HashSet<Texture> SharedTextures = new HashSet<Texture>();

		public StatValue<int> Vertices = new StatValue<int>(0);
		public StatValue<int> Triangles = new StatValue<int>(0);
		public StatValue<long> VramUsage = new StatValue<long>(0);

		private Dictionary<Type, IAddonData> _addonDataMap = new Dictionary<Type, IAddonData>();

		public bool IsEditorOnly { get; set; }

		public ResourceInventory Inventory { get; } = new ResourceInventory();

		public T GetAddonData<T>() where T : IAddonData, new()
		{
			var type = typeof(T);
			if (!_addonDataMap.TryGetValue(type, out var data))
			{
				data = new T();
				_addonDataMap[type] = data;
			}
			return (T)data;
		}

		public void SetAddonData<T>(T data) where T : class, IAddonData
		{
			_addonDataMap[typeof(T)] = data;
		}

		public void Merge(NodeStats other)
		{
			Vertices.Default += other.Vertices.Default;
			Triangles.Default += other.Triangles.Default;

			SharedMaterials.UnionWith(other.SharedMaterials);
			SharedTextures.UnionWith(other.SharedTextures);

			foreach (var kv in other._addonDataMap)
			{
				var myAddonData = GetOrAddByType(kv.Key);
				myAddonData.Merge(kv.Value);
			}

			foreach (var kvp in other.Inventory.Map)
			{
				foreach (var ctx in kvp.Value)
				{
					Inventory.Register(kvp.Key, ctx);
				}
			}
		}

		private IAddonData GetOrAddByType(Type type)
		{
			if (!_addonDataMap.TryGetValue(type, out var data))
			{
				data = (IAddonData)Activator.CreateInstance(type);
				_addonDataMap[type] = data;
			}
			return data;
		}
	}
}
