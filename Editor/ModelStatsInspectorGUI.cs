using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using net.bekobeko.modelstatsviewer.editor.core;
using net.bekobeko.modelstatsviewer.editor.localization;
using net.bekobeko.modelstatsviewer.editor.ui;

namespace net.bekobeko.modelstatsviewer.editor
{
	[InitializeOnLoad]
	public static class ModelStatsInspectorGUI
	{
		private static int _lastRootId;
		private static bool _needsUpdate = true;
		private static long _lastRenderedVersion = -1;

		private static List<IModelStatsDrawer> _sectionDrawers;

		private const string FoldoutKey = "net.bekobeko.modelstats.isfolded";
		private const string DebugKey = "net.bekobeko.modelstats.showdebug";
		private const string LangKey = "net.bekobeko.modelstats.language";

		static ModelStatsInspectorGUI()
		{
			InitializeDrawers();

			EditorApplication.delayCall += () =>
			{
				Localization.LoadLanguage(EditorPrefs.GetString(LangKey, "ja"));
				Editor.finishedDefaultHeaderGUI += OnPostHeaderGUI;
			};

			Selection.selectionChanged += OnSelectionChanged;
			EditorApplication.hierarchyChanged += RequestForceUpdate;
			Undo.undoRedoPerformed += RequestForceUpdate;
			Undo.postprocessModifications += (mod) => { RequestForceUpdate(); return mod; };
		}

		private static void InitializeDrawers()
		{
			_sectionDrawers = AppDomain.CurrentDomain.GetAssemblies()
				.SelectMany(s => s.GetTypes())
				.Where(p => typeof(IModelStatsDrawer).IsAssignableFrom(p) && !p.IsInterface && !p.IsAbstract)
				.Select(t => (IModelStatsDrawer)Activator.CreateInstance(t))
				.OrderBy(d => d.Priority)
				.ToList();
		}

		private static void OnSelectionChanged()
		{
			var target = Selection.activeGameObject;
			if (target != null && target.scene.IsValid())
			{
				var currentRootId = target.transform.root.gameObject.GetInstanceID();
				if (currentRootId != _lastRootId) _needsUpdate = true;
			}
			UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
		}

		private static void RequestForceUpdate()
		{
			_needsUpdate = true;
			UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
		}

		private static void OnPostHeaderGUI(Editor editor)
		{
			if (editor == null || editor.target == null) return;
			var target = editor.target as GameObject;
			if (target == null || !target.scene.IsValid()) return;

			DrawStatisticsUI(target);
		}

		private static void DrawStatisticsUI(GameObject target)
		{
			var root = target.transform.root.gameObject;
			int rootId = root.GetInstanceID();

			if (_needsUpdate || rootId != _lastRootId)
			{
				ModelStatsEngine.GetOrCalculate(root);
				_lastRootId = rootId;
				_needsUpdate = false;
			}
			var currentStats = ModelStatsEngine.GetCurrentStats(target);
			if (currentStats == null) return;

			var rootStats = ModelStatsEngine.FindAvatarRoot(target) ?? currentStats;

			bool isFolded = EditorPrefs.GetBool(FoldoutKey, true);
			bool nextFolded = EditorGUILayout.BeginFoldoutHeaderGroup(isFolded, Localization.Get("Inspector.Title"));
			if (nextFolded != isFolded) EditorPrefs.SetBool(FoldoutKey, nextFolded);

			if (nextFolded)
			{
				using (new EditorGUILayout.VerticalScope(GUI.skin.box))
				{
					if (target.CompareTag("EditorOnly") || currentStats.IsEditorOnly)
					{
						EditorGUILayout.HelpBox(Localization.Get("Inspector.EditorOnlyWarn"), MessageType.None);
					}

					foreach (var drawer in _sectionDrawers)
					{
						drawer.OnGUI(target, currentStats, rootStats);
					}

					DrawSettingsAndDebug();
				}
			}
			EditorGUILayout.EndFoldoutHeaderGroup();

			if (Event.current.type == EventType.Repaint)
				_lastRenderedVersion = ModelStatsEngine.GetCacheVersion();
		}

		private static void DrawSettingsAndDebug()
		{
			EditorGUILayout.Space();
			bool showDebug = EditorPrefs.GetBool(DebugKey, false);
			string lang = EditorPrefs.GetString(LangKey, "ja");

			using (new EditorGUILayout.HorizontalScope())
			{
				bool nextShowDebug = EditorGUILayout.ToggleLeft(Localization.Get("Inspector.ShowDebug"), showDebug, EditorStyles.miniLabel, GUILayout.Width(120));
				if (nextShowDebug != showDebug) EditorPrefs.SetBool(DebugKey, nextShowDebug);

				GUILayout.FlexibleSpace();

				string[] langOptions = { "日本語", "English" };
				int langIndex = lang == "en" ? 1 : 0;
				int newLangIndex = EditorGUILayout.Popup(langIndex, langOptions, GUILayout.Width(100));
				if (newLangIndex != langIndex)
				{
					string newLang = newLangIndex == 1 ? "en" : "ja";
					EditorPrefs.SetString(LangKey, newLang);
					Localization.LoadLanguage(newLang);
					RequestForceUpdate();
				}
			}

			if (showDebug)
			{
				using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
				{
					long version = ModelStatsEngine.GetCacheVersion();
					bool isNew = version != _lastRenderedVersion;
					var state = isNew ? $"<color=cyan>{Localization.Get("Inspector.Recalculated")}</color>" : $"<color=lime>{Localization.Get("Inspector.Cached")}</color>";
					var time = isNew ? $"{ModelStatsEngine.GetCalculationTimeMs():F2} ms" : "0.00 ms";

					var style = new GUIStyle(EditorStyles.miniLabel) { richText = true };
					EditorGUILayout.LabelField($"{Localization.Get("Inspector.State")}: {state} (Ver: {version})", style);
					EditorGUILayout.LabelField($"{Localization.Get("Inspector.CalcTime")}: {time}", EditorStyles.miniLabel);
				}
			}
		}
	}
}
