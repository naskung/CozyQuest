using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CozyQuest
{
    /// <summary>Every word the player reads, in their language. Each language is one text file,
    /// <c>Assets/CozyQuest/Resources/Languages/&lt;code&gt;.txt</c>, of <c>key = text</c> lines; English is the source and
    /// fills in anything a translation is missing. <c>{0}</c>, <c>{1}</c> are filled in by <see cref="F"/>; control
    /// tokens such as <c>{Use}</c> become the key set in Settings when the text is shown.</summary>
    public static class Lang
    {
        public static readonly string[] Codes = { "en", "th", "zh", "ja", "ko", "ru", "ar" };
        /// <summary>Each language's name in itself, for the Settings list.</summary>
        public static readonly string[] Names = { "English", "ไทย", "简体中文", "日本語", "한국어", "Русский", "العربية" };
        const string Pref = "CozyQuest.Language";
        static Dictionary<string, string> english, table;
        static string current;
        public static event Action Changed;
        public static string Current { get { Load(); return current; } }
        public static int Index => Mathf.Max(0, Array.IndexOf(Codes, Current));
        public static bool RightToLeft => Current == "ar";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { english = table = null; current = null; Changed = null; }

        public static string T(string key) => T(key, null);
        /// <summary>The text for a key in the current language, else in English, else <paramref name="fallback"/>, else the key.</summary>
        public static string T(string key, string fallback)
        {
            if (string.IsNullOrEmpty(key)) return fallback ?? "";
            Load();
            if (table.TryGetValue(key, out string text)) return text;
            if (english.TryGetValue(key, out text)) return text;
            return fallback ?? key;
        }
        /// <summary>The English text for a key, whatever language is being played: what the village builder bakes.</summary>
        public static string English(string key) { Load(); return english.TryGetValue(key, out string text) ? text : key; }
        /// <summary>Every English key and text, for matching labels baked in English to their keys.</summary>
        public static IReadOnlyDictionary<string, string> EnglishTable { get { Load(); return english; } }
        public static bool Has(string key) { Load(); return english.ContainsKey(key) || table.ContainsKey(key); }
        /// <summary>The text for a key with {0}, {1}… filled in.</summary>
        public static string F(string key, params object[] args)
        {
            string text = T(key);
            for (int i = 0; i < args.Length; i++) text = text.Replace("{" + i + "}", args[i]?.ToString() ?? "");
            return text;
        }
        /// <summary>Switches language, keeps it for next time, and tells every open window and label.</summary>
        public static void Set(string code, bool keep = true)
        {
            if (Array.IndexOf(Codes, code) < 0) code = "en";
            Load();
            if (code == current) return;
            current = code;
            table = code == "en" ? english : Read(code);
            if (keep) { PlayerPrefs.SetString(Pref, code); PlayerPrefs.Save(); }
            version++;
            Changed?.Invoke();
        }
        static void Load()
        {
            if (table != null) return;
            VillageKeys.Changed -= Invalidate; VillageKeys.Changed += Invalidate;
            english = Read("en");
            current = PlayerPrefs.GetString(Pref, "en");
            if (Array.IndexOf(Codes, current) < 0) current = "en";
            table = current == "en" ? english : Read(current);
        }
        /// <summary>Reads one language file. Lines are <c>key = text</c>; <c>#</c> starts a comment; <c>\n</c> is a line break.</summary>
        public static Dictionary<string, string> Read(string code)
        {
            var found = new Dictionary<string, string>();
            var asset = Resources.Load<TextAsset>("Languages/" + code);
            if (!asset) return found;
            foreach (string raw in asset.text.Split('\n'))
            {
                string line = raw.TrimEnd('\r');
                if (line.Length == 0 || line[0] == '#') continue;
                int split = line.IndexOf(" = ", StringComparison.Ordinal);
                if (split <= 0) continue;
                found[line.Substring(0, split).Trim()] = line.Substring(split + 3).Replace("\\n", "\n");
            }
            return found;
        }
        /// <summary>Puts text on a label the way the language needs it: control keys filled in, and for Arabic joined
        /// letters, right to left, with lines broken to the label's width.</summary>
        public static void Show(Text label, string text)
        {
            if (!label) return;
            text ??= "";
            // Most labels are set every frame to the same words: only lay them out again when something changed.
            if (shown.TryGetValue(label, out var last) && last.text == text && last.version == version && label.text == last.result) return;
            string raw = text;
            text = VillageKeys.Say(text);
            if (RightToLeft) text = ArabicText.Layout(label, text);
            else ArabicText.Align(label, false);
            if (label.text != text) label.text = text;
            shown[label] = (raw, version, text);
        }
        static readonly Dictionary<Text, (string text, int version, string result)> shown = new Dictionary<Text, (string, int, string)>();
        // Bumped when the language or a key binding changes, so every label is laid out afresh.
        static int version;
        public static void Invalidate() => version++;
    }
}
