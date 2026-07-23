using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using net.bekobeko.modelstatsviewer.editor.core;
using net.bekobeko.modelstatsviewer.editor.localization;

namespace net.bekobeko.modelstatsviewer.editor.ui.texture
{
	[CustomResourceDrawer(typeof(Texture))]
	public class TextureItemDrawer : IResourceDrawer
	{
		private const int PreviewSize = 64;

		public void DrawItem(Object obj, NodeStats currentStats, NodeStats rootStats)
		{
			var tex = obj as Texture;
			if (tex == null) return;

			string path = AssetDatabase.GetAssetPath(tex);
			var importer = AssetImporter.GetAtPath(path) as TextureImporter;

			using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
			{
				using (new EditorGUILayout.HorizontalScope())
				{
					DrawPreview(tex);
					GUILayout.Space(8);

					using (new EditorGUILayout.VerticalScope())
					{
						using (new EditorGUILayout.HorizontalScope())
						{
							EditorGUILayout.ObjectField(tex, typeof(Texture), false);
							GUILayout.FlexibleSpace();
							GUILayout.Label($"{Localization.Get("Texture.Resolution")}: {tex.width}x{tex.height}", EditorStyles.boldLabel);
						}
						using (new EditorGUILayout.HorizontalScope())
						{
							GUILayout.Label($"{Localization.Get("Texture.Format")}: {tex.graphicsFormat}");
							GUILayout.FlexibleSpace();

							long vramBytes = ModelStatsUtility.GetStorageMemorySize(tex);
							string vramStr = ModelStatsUtility.FormatBytes(vramBytes);

							GUILayout.Label($"{Localization.Get("Texture.Vram")}:", EditorStyles.boldLabel, GUILayout.Width(80));
							GUILayout.Label(vramStr, EditorStyles.boldLabel);
						}

						if (importer != null)
						{
							DrawImportSettingsReadOnly(importer);
						}
						else
						{
							GUILayout.Label("(Built-in or non-editable texture)", EditorStyles.miniLabel);
						}
					}
				}

				GUILayout.Space(4);
				DrawUsedMaterials(tex, rootStats);
			}
		}

		private void DrawImportSettingsReadOnly(TextureImporter importer)
		{
			EditorGUILayout.LabelField(Localization.Get("Texture.MaxSize"), importer.maxTextureSize.ToString(), EditorStyles.miniLabel);
			EditorGUILayout.LabelField(Localization.Get("Texture.Compression"), importer.textureCompression.ToString(), EditorStyles.miniLabel);
		}

		private void DrawPreview(Texture tex)
		{
			Texture previewTex = AssetPreview.GetAssetPreview(tex) ?? tex;
			GUILayout.Box(previewTex, GUILayout.Width(PreviewSize), GUILayout.Height(PreviewSize));
		}

		private void DrawUsedMaterials(Texture tex, NodeStats rootStats)
		{
			var contexts = rootStats.Inventory.GetContexts(tex);
			if (contexts.Count == 0) return;

			var groups = contexts.GroupBy(ctx => ctx.Owner).ToList();

			string foldKey = $"msv_tex_usage_{tex.GetInstanceID()}";
			bool isFolded = EditorPrefs.GetBool(foldKey, false);

			using (new EditorGUI.IndentLevelScope())
			{
				isFolded = EditorGUILayout.Foldout(isFolded, $"{Localization.Get("Texture.UsedBy")} ({groups.Count})", true);
				if (isFolded)
				{
					using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
					{
						foreach (var group in groups)
						{
							var mat = group.Key as Material;
							if (mat == null) continue;
							DrawMaterialGroup(tex, mat, group.ToList());
						}
					}
				}
			}
			EditorPrefs.SetBool(foldKey, isFolded);
		}

		private void DrawMaterialGroup(Texture tex, Material mat, List<ResourceContext> contexts)
		{
			string subFoldKey = $"msv_tex_mat_sub_{tex.GetInstanceID()}_{mat.GetInstanceID()}";
			bool isSubFolded = EditorPrefs.GetBool(subFoldKey, false);

			using (new EditorGUILayout.VerticalScope())
			{
				using (new EditorGUILayout.HorizontalScope())
				{
					var preview = AssetPreview.GetAssetPreview(mat);
					if (preview != null) GUILayout.Label(preview, GUILayout.Width(16), GUILayout.Height(16));
					isSubFolded = EditorGUILayout.Foldout(isSubFolded, mat.name, true);
					EditorGUILayout.ObjectField(mat, typeof(Material), false);
				}

				if (isSubFolded)
				{
					using (new EditorGUI.IndentLevelScope())
					{
						foreach (var ctx in contexts)
						{
							using (new EditorGUILayout.HorizontalScope())
							{
								GUILayout.Label("• " + ctx.PropertyPath, EditorStyles.miniLabel);
								GUILayout.Label($"[{ctx.Source.DisplayName}]", EditorStyles.miniLabel);
								GUILayout.FlexibleSpace();
							}
						}
					}
				}
			}
			EditorPrefs.SetBool(subFoldKey, isSubFolded);
		}
	}
}
