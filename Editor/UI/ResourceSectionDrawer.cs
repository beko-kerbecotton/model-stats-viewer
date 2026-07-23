using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using net.bekobeko.modelstatsviewer.editor.core;
using net.bekobeko.modelstatsviewer.editor.localization;

namespace net.bekobeko.modelstatsviewer.editor.ui
{
	/// <summary>
	/// リソースセクション描画の抽象基底クラス
	/// </summary>
	public abstract class ResourceSectionDrawer<T> : IModelStatsDrawer where T : Object
	{
		public abstract int Priority { get; }
		public abstract string SectionId { get; }
		public abstract string SectionNameKey { get; }
		protected abstract string PrefsKey { get; }
		protected abstract string LabelKey { get; }
		protected abstract IResourceDrawer ItemDrawer { get; }

		public void OnGUI(GameObject target, NodeStats currentStats, NodeStats rootStats)
		{
			var resources = GetResourceSet(currentStats);
			if (resources == null || resources.Count == 0) return;

			bool isFolded = EditorPrefs.GetBool(PrefsKey, false);
			EditorGUI.indentLevel++;
			bool nextFolded = EditorGUILayout.Foldout(isFolded, $"{Localization.Get(LabelKey)} ({resources.Count})", true);
			EditorGUI.indentLevel--;

			if (nextFolded != isFolded) EditorPrefs.SetBool(PrefsKey, nextFolded);

			if (nextFolded)
			{
				using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
				{
					foreach (var res in resources)
					{
						if (res != null) ItemDrawer.DrawItem(res, currentStats, rootStats);
					}
				}
			}
		}

		protected abstract HashSet<T> GetResourceSet(NodeStats stats);
	}
}
