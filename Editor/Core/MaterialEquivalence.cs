using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace net.bekobeko.modelstatsviewer.editor.core
{
	/// <summary>
	/// シェーダー・キーワード・全プロパティ値が一致するマテリアル（=重複インスタンス）をグループ化するユーティリティ
	/// </summary>
	public static class MaterialEquivalence
	{
		/// <summary>
		/// 渡されたマテリアル集合を同値グループに分け、2件以上のグループのみを返す
		/// </summary>
		public static List<List<Material>> GroupDuplicates(IEnumerable<Material> materials)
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

		/// <summary>シェーダー・キーワード・全プロパティ値が一致するかどうかを判定する</summary>
		private static bool AreEquivalent(Material a, Material b)
		{
			if (a.shader != b.shader) return false;
			if (!a.shaderKeywords.OrderBy(k => k).SequenceEqual(b.shaderKeywords.OrderBy(k => k))) return false;

			foreach (var prop in ModelStatsUtility.GetShaderProperties(a.shader))
			{
				switch (prop.Type)
				{
					case UnityEditor.ShaderUtil.ShaderPropertyType.Color:
						if (a.GetColor(prop.Name) != b.GetColor(prop.Name)) return false;
						break;
					case UnityEditor.ShaderUtil.ShaderPropertyType.Vector:
						if (a.GetVector(prop.Name) != b.GetVector(prop.Name)) return false;
						break;
					case UnityEditor.ShaderUtil.ShaderPropertyType.Float:
					case UnityEditor.ShaderUtil.ShaderPropertyType.Range:
						if (!Mathf.Approximately(a.GetFloat(prop.Name), b.GetFloat(prop.Name))) return false;
						break;
					case UnityEditor.ShaderUtil.ShaderPropertyType.TexEnv:
						if (a.GetTexture(prop.Name) != b.GetTexture(prop.Name)) return false;
						if (a.GetTextureOffset(prop.Name) != b.GetTextureOffset(prop.Name)) return false;
						if (a.GetTextureScale(prop.Name) != b.GetTextureScale(prop.Name)) return false;
						break;
				}
			}
			return true;
		}
	}
}
