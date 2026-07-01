using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace net.bekobeko.modelstatsviewer.editor.core
{
	/// <summary>
	/// モデル統計の計算に使用するユーティリティメソッドを提供します
	/// </summary>
	public static class ModelStatsUtility
	{
		private static MethodInfo _getStorageMemorySizeLong;

		/// <summary>
		/// テクスチャのストレージメモリサイズ(圧縮後)を取得します
		/// </summary>
		public static long GetStorageMemorySize(Texture tex)
		{
			if (tex == null) return 0;

			if (_getStorageMemorySizeLong == null)
			{
				var assembly = Assembly.GetAssembly(typeof(Editor));
				var type = assembly.GetType("UnityEditor.TextureUtil");
				_getStorageMemorySizeLong = type?.GetMethod("GetStorageMemorySizeLong",
					BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			}

			if (_getStorageMemorySizeLong != null)
			{
				return (long)_getStorageMemorySizeLong.Invoke(null, new object[] { tex });
			}

			// フォールバック
			return UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(tex);
		}

		/// <summary>
		/// バイト数を読みやすい単位(KB, MB等)に変換します
		/// </summary>
		public static string FormatBytes(long bytes)
		{
			string[] Suffix = { "B", "KB", "MB", "GB", "TB" };
			int i;
			double dblSByte = bytes;
			for (i = 0; i < Suffix.Length && bytes >= 1024; i++, bytes /= 1024)
			{
				dblSByte = bytes / 1024.0;
			}

			// 0Bの場合は小数点なし、それ以外は小数点2桁
			return i == 0 ? $"{dblSByte:0} {Suffix[i]}" : $"{dblSByte:0.00} {Suffix[i]}";
		}

		/// <summary>
		/// マテリアルが参照するすべてのテクスチャを取得します
		/// </summary>
		public static List<Texture> GetTexturesFromMaterial(Material mat)
		{
			var results = new List<Texture>();
			if (mat == null) return results;

			var shader = mat.shader;
			if (shader == null) return results;

			int count = ShaderUtil.GetPropertyCount(shader);
			for (int i = 0; i < count; i++)
			{
				if (ShaderUtil.GetPropertyType(shader, i) == ShaderUtil.ShaderPropertyType.TexEnv)
				{
					var propName = ShaderUtil.GetPropertyName(shader, i);
					var tex = mat.GetTexture(propName);
					if (tex != null && !results.Contains(tex))
					{
						results.Add(tex);
					}
				}
			}
			return results;
		}

		/// <summary>
		/// マテリアル内のテクスチャプロパティ名を取得します
		/// </summary>
		public static string GetTexturePropertyName(Material mat, Texture tex)
		{
			if (mat == null || tex == null) return string.Empty;

			var shader = mat.shader;
			if (shader == null) return string.Empty;

			int count = ShaderUtil.GetPropertyCount(shader);
			for (int i = 0; i < count; i++)
			{
				if (ShaderUtil.GetPropertyType(shader, i) == ShaderUtil.ShaderPropertyType.TexEnv)
				{
					var propName = ShaderUtil.GetPropertyName(shader, i);
					if (mat.GetTexture(propName) == tex)
					{
						return propName;
					}
				}
			}
			return string.Empty;
		}
	}
}
