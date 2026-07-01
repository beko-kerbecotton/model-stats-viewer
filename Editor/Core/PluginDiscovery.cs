using System;
using System.Collections.Generic;
using System.Linq;

namespace net.bekobeko.modelstatsviewer.editor.core
{
	/// <summary>
	/// アセンブリ全体から指定インターフェースの実装クラスを検索するための共通ヘルパー。
	/// Collector/Modifier/Drawer/ResourceDrawerの各レジストリで重複していた走査ロジックを集約する。
	/// </summary>
	public static class PluginDiscovery
	{
		/// <summary>指定インターフェース(または基底型) Tを実装する、インスタンス化可能な型を全アセンブリから検索する</summary>
		public static IEnumerable<Type> FindTypes<T>()
		{
			return AppDomain.CurrentDomain.GetAssemblies()
				.SelectMany(s => s.GetTypes())
				.Where(t => typeof(T).IsAssignableFrom(t) && !t.IsInterface && !t.IsAbstract);
		}

		/// <summary>Tの実装型を検索し、インスタンス化した上でpriorityの昇順に並べて返す</summary>
		public static List<T> FindAndCreate<T>(Func<T, int> priority) where T : class
		{
			return FindTypes<T>()
				.Select(t => (T)Activator.CreateInstance(t))
				.OrderBy(priority)
				.ToList();
		}
	}
}
