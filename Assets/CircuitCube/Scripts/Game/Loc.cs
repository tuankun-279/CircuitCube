using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace CircuitCube.Game
{
    /// <summary>
    /// The game's languages. English is the source text, so code writes <c>Loc.T("Level complete")</c> and a missing
    /// translation simply shows the English. Sentences with numbers or names use a format:
    /// <c>Loc.F("Level {0} / {1}", n, total)</c>. Texts placed in the UI prefab carry a <see cref="CircuitCube.UI.LocText"/>
    /// and follow <see cref="Changed"/>. The first start picks the phone's language; Settings can change it.
    /// Vietnamese lives in <see cref="LocVi"/>; every other language is a table in Resources/Lang/&lt;code&gt;.json
    /// (see <see cref="LangFile"/>), made by Tools/Lang/lang_tool.py.
    /// </summary>
    public static class Loc
    {
        /// <summary>Language codes in the order of the Settings buttons.</summary>
        public static readonly string[] Languages = { "en", "vi", "de", "fr", "es", "it", "pt", "ja", "ko" };

        /// <summary>Each language's own name, in the order of <see cref="Languages"/>.</summary>
        public static readonly string[] Names = { "English", "Ti\u1ebfng Vi\u1ec7t", "Deutsch", "Fran\u00e7ais", "Espa\u00f1ol", "Italiano", "Portugu\u00eas", "\u65e5\u672c\u8a9e", "\ud55c\uad6d\uc5b4" };

        /// <summary>Raised after the language changes.</summary>
        public static event Action Changed;

        static string _current;
        static Dictionary<string, string> _table;
        static readonly Dictionary<string, Dictionary<string, string>> Loaded = new Dictionary<string, Dictionary<string, string>>();

        public static string Current
        {
            get
            {
                if (_current == null) Apply(Pick(CubeSave.Settings.language));
                return _current;
            }
        }

        public static bool Vietnamese => Current == "vi";

        /// <summary>The culture used for dates and numbers in the current language.</summary>
        public static CultureInfo Culture
        {
            get
            {
                string code = Current == "pt" ? "pt-BR" : Current;
                try { return CultureInfo.GetCultureInfo(code); }
                catch (CultureNotFoundException) { return CultureInfo.InvariantCulture; }
            }
        }

        static string Pick(string saved)
        {
            if (Array.IndexOf(Languages, saved) >= 0) return saved;
            return FromSystem(Application.systemLanguage);
        }

        /// <summary>The game's language for a phone language (English when the game does not have it).</summary>
        public static string FromSystem(SystemLanguage system)
        {
            switch (system)
            {
                case SystemLanguage.Vietnamese: return "vi";
                case SystemLanguage.German: return "de";
                case SystemLanguage.French: return "fr";
                case SystemLanguage.Spanish: return "es";
                case SystemLanguage.Italian: return "it";
                case SystemLanguage.Portuguese: return "pt";
                case SystemLanguage.Japanese: return "ja";
                case SystemLanguage.Korean: return "ko";
                default: return "en";
            }
        }

        static void Apply(string lang)
        {
            _current = lang;
            _table = TableFor(lang);
        }

        /// <summary>The translations of one language, English text to translated text; null for English.</summary>
        public static Dictionary<string, string> TableFor(string lang)
        {
            if (lang == "en") return null;
            if (lang == "vi") return LocVi.Table;
            if (Loaded.TryGetValue(lang, out var cached)) return cached;
            var table = new Dictionary<string, string>();
            var asset = Resources.Load<TextAsset>("Lang/" + lang);
            if (asset != null)
            {
                var file = JsonUtility.FromJson<LangFile>(asset.text);
                if (file != null && file.items != null)
                    foreach (var item in file.items)
                        if (!string.IsNullOrEmpty(item.k) && !string.IsNullOrEmpty(item.v)) table[item.k] = item.v;
            }
            Loaded[lang] = table;
            return table;
        }

        /// <summary>Switch language, save the choice and refresh every text on screen.</summary>
        public static void Set(string lang)
        {
            if (Array.IndexOf(Languages, lang) < 0 || lang == Current) return;
            Apply(lang);
            CubeSave.Settings.language = lang;
            CubeSave.SaveSettings();
            GameAnalytics.Log("language", ("lang", lang));
            Changed?.Invoke();
        }

        /// <summary>The text in the current language (the English itself when there is no translation).</summary>
        public static string T(string english)
        {
            if (string.IsNullOrEmpty(english)) return english;
            if (_current == null && Current == "en") return english;
            return _table != null && _table.TryGetValue(english, out var t) ? t : english;
        }

        /// <summary>A short day and month in the current language, such as "3/12", "Dec 3" or "12月3日".</summary>
        public static string ShortDate(DateTime day)
        {
            switch (Current)
            {
                case "vi": return day.Day + "/" + day.Month;
                case "en": return day.ToString("MMM d", CultureInfo.InvariantCulture);
                case "ja": return day.Month + "\u6708" + day.Day + "\u65e5";
                case "ko": return day.Month + "\uc6d4 " + day.Day + "\uc77c";
                default: return day.ToString("d MMM", Culture);
            }
        }

        public static string F(string englishFormat, object a) => string.Format(T(englishFormat), a);
        public static string F(string englishFormat, object a, object b) => string.Format(T(englishFormat), a, b);
        public static string F(string englishFormat, object a, object b, object c) => string.Format(T(englishFormat), a, b, c);

        /// <summary>Upper case that keeps Vietnamese letters right (the invariant culture does).</summary>
        public static string Upper(string s) => s == null ? null : s.ToUpperInvariant();
    }

    /// <summary>One language file in Resources/Lang: its code, its own name and the English to translated pairs.</summary>
    [Serializable]
    public sealed class LangFile
    {
        public string code;
        public string name;
        public int rev;
        public LangItem[] items;
    }

    /// <summary>One English text (k) and its translation (v).</summary>
    [Serializable]
    public sealed class LangItem
    {
        public string k;
        public string v;
    }
}
