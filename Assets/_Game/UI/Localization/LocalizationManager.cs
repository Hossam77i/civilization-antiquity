using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.UI.Localization
{
    public enum Language
    {
        English = 0,
        Arabic = 1
    }

    /// <summary>
    /// Runtime localization service (EN/AR) with Arabic contextual shaping and RTL alignment helpers.
    /// Loads JSON string tables from Resources/Localization/.
    /// </summary>
    public sealed class LocalizationManager
    {
        private static LocalizationManager _instance;
        public static LocalizationManager Instance => _instance ??= new LocalizationManager();

        private readonly Dictionary<string, string> _strings = new Dictionary<string, string>(256, StringComparer.Ordinal);
        public Language CurrentLanguage { get; private set; } = Language.English;
        public bool IsRTL => CurrentLanguage == Language.Arabic;
        public event Action<Language> OnLanguageChanged;

        private LocalizationManager()
        {
            LoadLanguage(CurrentLanguage);
        }

        public void SetLanguage(Language language)
        {
            if (CurrentLanguage == language) return;
            CurrentLanguage = language;
            LoadLanguage(language);
            OnLanguageChanged?.Invoke(language);
        }

        public void ToggleLanguage()
        {
            SetLanguage(CurrentLanguage == Language.English ? Language.Arabic : Language.English);
        }

        public string T(string key)
        {
            if (string.IsNullOrEmpty(key)) return string.Empty;
            return _strings.TryGetValue(key, out var value) ? value : key;
        }

        public string T(string key, string fallback)
        {
            if (string.IsNullOrEmpty(key)) return fallback ?? string.Empty;
            return _strings.TryGetValue(key, out var value) ? value : (fallback ?? key);
        }

        /// <summary>
        /// Looks up a localization key and formats it for visual rendering (including Arabic shaping + BiDi RTL).
        /// </summary>
        public string TS(string key, string fallback = null, int maxCharsPerLine = 0)
        {
            string raw = fallback != null ? T(key, fallback) : T(key);
            return FormatForDisplay(raw, maxCharsPerLine);
        }

        public string FormatForDisplay(string raw, int maxCharsPerLine = 0)
        {
            if (string.IsNullOrEmpty(raw)) return string.Empty;
            return ArabicTextShaper.ContainsArabic(raw)
                ? ArabicTextShaper.Shape(raw, maxCharsPerLine)
                : raw;
        }

        public static LocalizationManager EnsureInitialized() => Instance;

        public TextAnchor ResolveAnchor(TextAnchor anchor) => ResolveAnchor(anchor, IsRTL);

        public static TextAnchor ResolveAnchor(TextAnchor anchor, bool rtl)
        {
            if (!rtl) return anchor;
            return anchor switch
            {
                TextAnchor.UpperLeft => TextAnchor.UpperRight,
                TextAnchor.MiddleLeft => TextAnchor.MiddleRight,
                TextAnchor.LowerLeft => TextAnchor.LowerRight,
                TextAnchor.UpperRight => TextAnchor.UpperLeft,
                TextAnchor.MiddleRight => TextAnchor.MiddleLeft,
                TextAnchor.LowerRight => TextAnchor.LowerLeft,
                _ => anchor
            };
        }

        public int ResolveHorizontalDirection(int leftToRight) => IsRTL ? -leftToRight : leftToRight;

        private void LoadLanguage(Language language)
        {
            _strings.Clear();
            string resourceName = language == Language.Arabic
                ? "Localization/strings_ar"
                : "Localization/strings_en";

            var asset = Resources.Load<TextAsset>(resourceName);
            if (asset == null || string.IsNullOrWhiteSpace(asset.text))
            {
                Debug.LogWarning($"[Localization] Missing string table: {resourceName}");
                return;
            }

            try
            {
                var parsed = JsonUtility.FromJson<LocalizationTable>(asset.text);
                if (parsed?.entries != null)
                {
                    for (int i = 0; i < parsed.entries.Length; i++)
                    {
                        var e = parsed.entries[i];
                        if (!string.IsNullOrEmpty(e.key))
                            _strings[e.key] = e.value ?? string.Empty;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Localization] Failed to parse {resourceName}: {ex.Message}");
            }

            if (_strings.Count == 0)
            {
                ParseEntriesFallback(asset.text);
            }
        }

        private void ParseEntriesFallback(string json)
        {
            int pos = 0;
            while (pos < json.Length)
            {
                int kIdx = json.IndexOf("\"key\"", pos, StringComparison.Ordinal);
                if (kIdx < 0) break;
                string key = ReadJsonStringAfterColon(json, kIdx + 5, out int afterKey);
                if (afterKey < 0) break;
                int vIdx = json.IndexOf("\"value\"", afterKey, StringComparison.Ordinal);
                if (vIdx < 0) break;
                string val = ReadJsonStringAfterColon(json, vIdx + 7, out int afterVal);
                if (afterVal < 0) break;
                if (!string.IsNullOrEmpty(key)) _strings[key] = val ?? string.Empty;
                pos = afterVal;
            }
        }

        private static string ReadJsonStringAfterColon(string json, int start, out int endPos)
        {
            endPos = -1;
            int q1 = json.IndexOf('"', start);
            if (q1 < 0) return null;
            var sb = new System.Text.StringBuilder();
            int i = q1 + 1;
            while (i < json.Length)
            {
                char c = json[i];
                if (c == '\\' && i + 1 < json.Length)
                {
                    char next = json[i + 1];
                    if (next == 'n') sb.Append('\n');
                    else if (next == 'r') sb.Append('\r');
                    else if (next == 't') sb.Append('\t');
                    else sb.Append(next);
                    i += 2;
                    continue;
                }
                if (c == '"')
                {
                    endPos = i + 1;
                    return sb.ToString();
                }
                sb.Append(c);
                i++;
            }
            return null;
        }

        [Serializable, UnityEngine.Scripting.Preserve]
        private sealed class LocalizationTable
        {
            [UnityEngine.Scripting.Preserve] public LocalizationEntry[] entries;
        }

        [Serializable, UnityEngine.Scripting.Preserve]
        private sealed class LocalizationEntry
        {
            [UnityEngine.Scripting.Preserve] public string key;
            [UnityEngine.Scripting.Preserve] public string value;
        }
    }
}
