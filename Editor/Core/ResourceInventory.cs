using System.Collections.Generic;
using System.Linq; // Any を使うために追加
using UnityEngine;

namespace net.bekobeko.modelstatsviewer.editor.core
{
	public class ResourceInventory
	{
		public Dictionary<Object, List<ResourceContext>> Map = new Dictionary<Object, List<ResourceContext>>();

		public void Register(Object asset, ResourceContext context)
		{
			if (asset == null) return;
			if (!Map.ContainsKey(asset)) Map[asset] = new List<ResourceContext>();

			var list = Map[asset];

			// --- 重複排除ロジック ---
			// 同じ Owner が、同じ PropertyPath で、既にこのアセットを参照しているなら登録しない
			bool alreadyRegistered = list.Any(c =>
				c.Owner == context.Owner &&
				c.PropertyPath == context.PropertyPath
			);

			if (alreadyRegistered) return;

			list.Add(context);
		}

		public List<ResourceContext> GetContexts(Object asset)
		{
			return Map.TryGetValue(asset, out var list) ? list : new List<ResourceContext>();
		}
	}
}