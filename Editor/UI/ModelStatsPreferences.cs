using System.Collections.Generic;
using UnityEditor;
using net.bekobeko.modelstatsviewer.editor.core;
using net.bekobeko.modelstatsviewer.editor.localization;

namespace net.bekobeko.modelstatsviewer.editor.ui
{
	/// <summary>
	/// Preferencesウィンドウでのセクション表示ON/OFFと開発者モードの管理
	/// </summary>
	public static class ModelStatsPreferences
	{
		private const string SectionVisibilityKeyPrefix = "net.bekobeko.modelstats.section.";
		private const string DeveloperModeKey = "net.bekobeko.modelstats.developermode";
		private const string LangKey = "net.bekobeko.modelstats.language";

		/// <summary>デフォルトで非表示にするセクションID（それ以外は初期状態で表示）</summary>
		private static readonly HashSet<string> DefaultHiddenSections = new HashSet<string> { "DownloadSize", "AssetHealth" };

		private static List<IModelStatsDrawer> _drawers;

		public static bool DeveloperMode
		{
			get => EditorPrefs.GetBool(DeveloperModeKey, false);
			set => EditorPrefs.SetBool(DeveloperModeKey, value);
		}

		public static bool IsSectionVisible(IModelStatsDrawer drawer)
		{
			bool defaultVisible = !DefaultHiddenSections.Contains(drawer.SectionId);
			return EditorPrefs.GetBool(SectionVisibilityKeyPrefix + drawer.SectionId, defaultVisible);
		}

		private static void SetSectionVisible(IModelStatsDrawer drawer, bool visible)
		{
			EditorPrefs.SetBool(SectionVisibilityKeyPrefix + drawer.SectionId, visible);
		}

		[SettingsProvider]
		public static SettingsProvider CreateSettingsProvider()
		{
			return new SettingsProvider("Preferences/Model Stats Viewer", SettingsScope.User)
			{
				label = "Model Stats Viewer",
				guiHandler = _ => DrawGUI(),
				keywords = new HashSet<string> { "Model", "Stats", "Viewer", "VRChat", "Avatar" }
			};
		}

		private static void DrawGUI()
		{
			if (!Localization.IsLoaded)
			{
				Localization.LoadLanguage(EditorPrefs.GetString(LangKey, "ja"));
			}

			if (_drawers == null)
			{
				_drawers = PluginDiscovery.FindAndCreate<IModelStatsDrawer>(d => d.Priority);
			}

			EditorGUILayout.Space();
			DeveloperMode = EditorGUILayout.ToggleLeft(Localization.Get("Prefs.DeveloperMode"), DeveloperMode);

			EditorGUILayout.Space();
			EditorGUILayout.LabelField(Localization.Get("Prefs.SectionsHeader"), EditorStyles.boldLabel);
			EditorGUILayout.HelpBox(Localization.Get("Prefs.SectionsHelp"), MessageType.None);

			using (new EditorGUI.IndentLevelScope())
			{
				foreach (var drawer in _drawers)
				{
					bool visible = IsSectionVisible(drawer);
					bool next = EditorGUILayout.ToggleLeft(Localization.Get(drawer.SectionNameKey), visible);
					if (next != visible) SetSectionVisible(drawer, next);
				}
			}
		}
	}
}
