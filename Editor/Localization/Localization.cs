using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace net.bekobeko.modelstatsviewer.editor.localization
{
	public static class Localization
	{
		private static Dictionary<string, string> _currentDictionary = new Dictionary<string, string>();
		private static string _currentLang = "";
		private static bool _isLoaded = false;

		public static void LoadLanguage(string langCode)
		{
			if (_currentLang == langCode && _isLoaded) return;

			try
			{
				_currentDictionary.Clear();

				string[] scriptGuids = AssetDatabase.FindAssets("Localization t:MonoScript");
				string baseDir = null;
				foreach (string guid in scriptGuids)
				{
					string scriptPath = AssetDatabase.GUIDToAssetPath(guid);
					if (scriptPath.Contains("net.bekobeko.modelstatsviewer"))
					{
						string localizationDir = Path.GetDirectoryName(scriptPath);
						baseDir = Path.GetDirectoryName(localizationDir);
						break;
					}
				}

				if (baseDir == null)
				{
					Debug.LogWarning("[ModelStats] Could not find base directory");
					_isLoaded = true;
					return;
				}

				string langDir = Path.Combine(baseDir, "Localization", langCode);
				if (!Directory.Exists(langDir))
				{
					langDir = Path.Combine(baseDir, "Localization", "en");
				}

				if (!Directory.Exists(langDir))
				{
					Debug.LogWarning($"[ModelStats] Language directory not found: {langDir}");
					_isLoaded = true;
					return;
				}

				string[] jsonFiles = Directory.GetFiles(langDir, "*.json");
				int totalEntries = 0;

				foreach (string jsonPath in jsonFiles)
				{
					if (File.Exists(jsonPath))
					{
						string jsonText = File.ReadAllText(jsonPath);
						var dict = ParseJsonToDictionary(jsonText);
						foreach (var kvp in dict)
						{
							_currentDictionary[kvp.Key] = kvp.Value;
						}
						totalEntries += dict.Count;
					}
				}

				_currentLang = langCode;
				_isLoaded = true;
				Debug.Log($"[ModelStats] Loaded {totalEntries} entries for '{langCode}'");
			}
			catch (Exception e)
			{
				Debug.LogError($"[ModelStats] Failed to load language '{langCode}': {e.Message}");
				_isLoaded = true;
			}
		}

		private static Dictionary<string, string> ParseJsonToDictionary(string jsonText)
		{
			var result = new Dictionary<string, string>();

			int itemsStart = jsonText.IndexOf("\"items\"");
			if (itemsStart < 0) return result;

			int arrayStart = jsonText.IndexOf('[', itemsStart);
			if (arrayStart < 0) return result;

			// items 配列の中身を抽出（ネストした{}を正しく処理）
			int depth = 0;
			int contentStart = -1;
			int contentEnd = -1;
			for (int i = arrayStart; i < jsonText.Length; i++)
			{
				char c = jsonText[i];
				if (c == '[')
				{
					if (depth == 0) contentStart = i + 1;
					depth++;
				}
				else if (c == ']')
				{
					depth--;
					if (depth == 0) { contentEnd = i; break; }
				}
			}

			if (contentStart < 0 || contentEnd < 0) return result;

			string content = jsonText.Substring(contentStart, contentEnd - contentStart);

			// 各エントリをパース（文字列内の{}を無視する）
			bool inString = false;
			bool escape = false;
			int objDepth = 0;
			int objStart = -1;

			for (int i = 0; i < content.Length; i++)
			{
				char c = content[i];

				if (escape)
				{
					escape = false;
					continue;
				}

				if (c == '\\' && inString)
				{
					escape = true;
					continue;
				}

				if (c == '"')
				{
					inString = !inString;
					continue;
				}

				if (inString) continue;

				if (c == '{')
				{
					if (objDepth == 0) objStart = i;
					objDepth++;
				}
				else if (c == '}')
				{
					objDepth--;
					if (objDepth == 0 && objStart >= 0)
					{
						string objJson = content.Substring(objStart, i - objStart + 1);
						var entry = ParseEntry(objJson);
						if (entry.HasValue)
						{
							result[entry.Value.key] = entry.Value.value;
						}
						objStart = -1;
					}
				}
			}

			return result;
		}

		private static (string key, string value)? ParseEntry(string json)
		{
			string key = null;
			string value = null;
			bool inString = false;
			bool escape = false;
			string currentKey = null;

			for (int i = 0; i < json.Length; i++)
			{
				char c = json[i];

				if (escape)
				{
					escape = false;
					continue;
				}

				if (c == '\\' && inString)
				{
					escape = true;
					continue;
				}

				if (c == '"')
				{
					inString = !inString;
					if (!inString)
					{
						int prevQuote = json.LastIndexOf('"', i - 1);
						if (prevQuote >= 0)
						{
							string str = json.Substring(prevQuote + 1, i - prevQuote - 1);
							if (currentKey == null) currentKey = str;
							else
							{
								if (currentKey == "key") key = str;
								else if (currentKey == "value") value = str;
								currentKey = null;
							}
						}
					}
				}
			}

			return (key != null) ? (key, value) : ((string key, string value)?)null;
		}

		public static string Get(string key)
		{
			try
			{
				if (!_isLoaded)
				{
					LoadLanguage("ja");
				}

				if (_currentDictionary.TryGetValue(key, out string value))
				{
					return value;
				}
			}
			catch (Exception e)
			{
				Debug.LogError($"[ModelStats] Failed to get localization for key '{key}': {e.Message}");
			}

			return key;
		}

		public static bool IsLoaded => _isLoaded;
	}
}
