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

		public readonly struct ShaderPropertyInfo
		{
			public readonly string Name;
			public readonly ShaderUtil.ShaderPropertyType Type;

			public ShaderPropertyInfo(string name, ShaderUtil.ShaderPropertyType type)
			{
				Name = name;
				Type = type;
			}
		}

		private static readonly Dictionary<Shader, ShaderPropertyInfo[]> ShaderPropertyCache =
			new Dictionary<Shader, ShaderPropertyInfo[]>();

		/// <summary>
		/// シェーダーのプロパティ一覧(名前・型)を取得します。同じシェーダーに対する2回目以降の呼び出しはキャッシュを返します。
		/// 複数箇所（テクスチャ抽出、マテリアル同値判定等）で同じ`ShaderUtil`列挙を繰り返さないための共有キャッシュ。
		/// </summary>
		public static ShaderPropertyInfo[] GetShaderProperties(Shader shader)
		{
			if (shader == null) return Array.Empty<ShaderPropertyInfo>();
			if (ShaderPropertyCache.TryGetValue(shader, out var cached)) return cached;

			int count = ShaderUtil.GetPropertyCount(shader);
			var props = new ShaderPropertyInfo[count];
			for (int i = 0; i < count; i++)
			{
				props[i] = new ShaderPropertyInfo(ShaderUtil.GetPropertyName(shader, i), ShaderUtil.GetPropertyType(shader, i));
			}

			ShaderPropertyCache[shader] = props;
			return props;
		}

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
			if (mat == null || mat.shader == null) return results;

			foreach (var prop in GetShaderProperties(mat.shader))
			{
				if (prop.Type != ShaderUtil.ShaderPropertyType.TexEnv) continue;

				var tex = mat.GetTexture(prop.Name);
				if (tex != null && !results.Contains(tex))
				{
					results.Add(tex);
				}
			}
			return results;
		}

		/// <summary>
		/// マテリアル内のテクスチャプロパティ名を取得します
		/// </summary>
		public static string GetTexturePropertyName(Material mat, Texture tex)
		{
			if (mat == null || tex == null || mat.shader == null) return string.Empty;

			foreach (var prop in GetShaderProperties(mat.shader))
			{
				if (prop.Type != ShaderUtil.ShaderPropertyType.TexEnv) continue;
				if (mat.GetTexture(prop.Name) == tex) return prop.Name;
			}
			return string.Empty;
		}
	}
}
