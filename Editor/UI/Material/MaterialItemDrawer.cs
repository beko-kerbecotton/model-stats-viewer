using System.Linq;
using UnityEditor;
using UnityEngine;
using net.bekobeko.modelstatsviewer.editor.core;
using net.bekobeko.modelstatsviewer.editor.localization;

namespace net.bekobeko.modelstatsviewer.editor.ui.material
{
	[CustomResourceDrawer(typeof(Material))]
	public class MaterialItemDrawer : IResourceDrawer
	{
		public void DrawItem(Object obj, NodeStats currentStats, NodeStats rootStats)
		{
			var mat = obj as Material;
			if (mat == null) return;

			var contexts = rootStats.Inventory.GetContexts(mat);

			bool isMA = contexts.Any(c => c.Source.Id.Contains("addon.modular_avatar"));
			bool isAnim = contexts.Any(c => c.Source.Id.Contains("core.animation"));

			using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
			{
				using (new EditorGUILayout.HorizontalScope())
				{
					EditorGUILayout.ObjectField(mat, typeof(Material), false);
					if (isMA) DrawBadge("MA", new Color(0f, 0.6f, 0.85f));
					if (isAnim) DrawBadge("Anim", new Color(0.8f, 0.6f, 0.3f));
					GUILayout.FlexibleSpace();
					GUILayout.Label($"{Localization.Get("Material.RenderQueue")}: {mat.renderQueue}");
				}

				DrawTextureList(mat);
				DrawUsageContexts(mat, rootStats);
			}
		}

		private void DrawTextureList(Material mat)
		{
			var textures = ModelStatsUtility.GetTexturesFromMaterial(mat);
			if (textures.Count == 0) return;

			string foldKey = $"msv_mat_tex_fold_{mat.GetInstanceID()}";
			bool isFolded = EditorPrefs.GetBool(foldKey, false);

			EditorGUI.indentLevel++;
			isFolded = EditorGUILayout.Foldout(isFolded, $"{Localization.Get("Material.UsedTextures")} ({textures.Count})", true);
			if (isFolded)
			{
				using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
				{
					foreach (var tex in textures)
					{
						if (tex == null) continue;
						using (new EditorGUILayout.HorizontalScope())
						{
							var preview = AssetPreview.GetAssetPreview(tex);
							if (preview != null) GUILayout.Label(preview, GUILayout.Width(16), GUILayout.Height(16));
							EditorGUILayout.ObjectField(tex, typeof(Texture), false);
						}
					}
				}
			}
			EditorGUI.indentLevel--;
			EditorPrefs.SetBool(foldKey, isFolded);
		}

		private void DrawUsageContexts(Material mat, NodeStats rootStats)
		{
			var contexts = rootStats.Inventory.GetContexts(mat);
			if (contexts.Count == 0) return;

			string foldKey = $"msv_mat_usage_fold_{mat.GetInstanceID()}";
			bool isFolded = EditorPrefs.GetBool(foldKey, false);

			EditorGUI.indentLevel++;
			isFolded = EditorGUILayout.Foldout(isFolded, $"{Localization.Get("Material.UsedBy")} ({contexts.Count})", true);
			if (isFolded)
			{
				using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
				{
					foreach (var ctx in contexts)
					{
						using (new EditorGUILayout.HorizontalScope())
						{
							EditorGUILayout.ObjectField(ctx.Owner, ctx.Owner.GetType(), false);
							GUILayout.Label($"({ctx.PropertyPath})");
							GUILayout.Label($"[{ctx.Source.DisplayName}]");
						}
					}
				}
			}
			EditorGUI.indentLevel--;
			EditorPrefs.SetBool(foldKey, isFolded);
		}

		private void DrawBadge(string text, Color color)
		{
			var style = new GUIStyle(EditorStyles.miniLabel)
			{
				fontSize = 14,
				fontStyle = FontStyle.Bold,
				normal = { textColor = Color.white },
				alignment = TextAnchor.MiddleCenter
			};

			var content = new GUIContent(text);
			var size = style.CalcSize(content);

			float width = size.x + 4;
			float height = 18;

			Rect rect = GUILayoutUtility.GetRect(width, height, GUILayout.ExpandWidth(true));
			rect.y += 2;

			EditorGUI.DrawRect(rect, color);
			GUI.Label(rect, text, style);
		}
	}
}
