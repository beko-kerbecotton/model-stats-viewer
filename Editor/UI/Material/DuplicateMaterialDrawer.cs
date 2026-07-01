using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using net.bekobeko.modelstatsviewer.editor.core;
using net.bekobeko.modelstatsviewer.editor.localization;

namespace net.bekobeko.modelstatsviewer.editor.ui.material
{
	/// <summary>
	/// シェーダーとプロパティ値が完全一致するのに別インスタンスになっているマテリアルを検出して警告するセクション
	/// </summary>
	public class DuplicateMaterialDrawer : IModelStatsDrawer
	{
		public int Priority => 11;

		private const string FoldKey = "msv_dup_mat_fold";

		public void OnGUI(GameObject target, NodeStats currentStats, NodeStats rootStats)
		{
			var groups = GroupEquivalentMaterials(currentStats.SharedMaterials);
			if (groups.Count == 0) return;

			bool isFolded = EditorPrefs.GetBool(FoldKey, false);
			EditorGUI.indentLevel++;
			bool nextFolded = EditorGUILayout.Foldout(isFolded, $"{Localization.Get("DupMat.Title")} ({groups.Count})", true);
			EditorGUI.indentLevel--;

			if (nextFolded != isFolded) EditorPrefs.SetBool(FoldKey, nextFolded);
			if (!nextFolded) return;

			using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
			{
				foreach (var group in groups)
				{
					EditorGUILayout.LabelField($"{group[0].shader.name} ({group.Count})", EditorStyles.boldLabel);
					using (new EditorGUI.IndentLevelScope())
					{
						foreach (var mat in group)
						{
							EditorGUILayout.ObjectField(mat, typeof(Material), false);
						}
					}
				}
			}
		}

		private static List<List<Material>> GroupEquivalentMaterials(IEnumerable<Material> materials)
		{
			var groups = new List<List<Material>>();

			foreach (var mat in materials)
			{
				if (mat == null || mat.shader == null) continue;

				var group = groups.FirstOrDefault(g => AreEquivalent(g[0], mat));
				if (group != null) group.Add(mat);
				else groups.Add(new List<Material> { mat });
			}

			return groups.Where(g => g.Count > 1).ToList();
		}

		/// <summary>シェーダー・キーワード・全プロパティ値が一致するかどうかを判定する（インスタンスの重複検出用）</summary>
		private static bool AreEquivalent(Material a, Material b)
		{
			if (a.shader != b.shader) return false;
			if (!a.shaderKeywords.OrderBy(k => k).SequenceEqual(b.shaderKeywords.OrderBy(k => k))) return false;

			int count = ShaderUtil.GetPropertyCount(a.shader);
			for (int i = 0; i < count; i++)
			{
				var propName = ShaderUtil.GetPropertyName(a.shader, i);
				switch (ShaderUtil.GetPropertyType(a.shader, i))
				{
					case ShaderUtil.ShaderPropertyType.Color:
						if (a.GetColor(propName) != b.GetColor(propName)) return false;
						break;
					case ShaderUtil.ShaderPropertyType.Vector:
						if (a.GetVector(propName) != b.GetVector(propName)) return false;
						break;
					case ShaderUtil.ShaderPropertyType.Float:
					case ShaderUtil.ShaderPropertyType.Range:
						if (!Mathf.Approximately(a.GetFloat(propName), b.GetFloat(propName))) return false;
						break;
					case ShaderUtil.ShaderPropertyType.TexEnv:
						if (a.GetTexture(propName) != b.GetTexture(propName)) return false;
						if (a.GetTextureOffset(propName) != b.GetTextureOffset(propName)) return false;
						if (a.GetTextureScale(propName) != b.GetTextureScale(propName)) return false;
						break;
				}
			}
			return true;
		}
	}
}
