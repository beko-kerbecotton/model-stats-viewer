using System;
using System.Collections.Generic;
using System.Reflection;
using net.bekobeko.modelstatsviewer.editor.core;

namespace net.bekobeko.modelstatsviewer.editor.ui
{
	/// <summary>
	/// リソースドロワーの登録・検索を行うレジストリ
	/// </summary>
	public static class ResourceDrawerRegistry
	{
		private static Dictionary<Type, IResourceDrawer> _drawers;

		/// <summary>
		/// ドレワーを初期化する
		/// </summary>
		public static void Initialize()
		{
			if (_drawers != null) return;

			_drawers = new Dictionary<Type, IResourceDrawer>();

			foreach (var type in PluginDiscovery.FindTypes<IResourceDrawer>())
			{
				var attr = type.GetCustomAttribute<CustomResourceDrawerAttribute>();
				if (attr != null)
				{
					_drawers[attr.TargetType] = (IResourceDrawer)Activator.CreateInstance(type);
				}
			}
		}

		/// <summary>
		/// 指定された型に対応するドロワーを取得する
		/// </summary>
		public static IResourceDrawer GetDrawer(Type type)
		{
			Initialize();
			return _drawers.TryGetValue(type, out var drawer) ? drawer : null;
		}
	}
}
