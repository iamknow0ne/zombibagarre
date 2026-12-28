using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;

// Every word on screen, in English and French. The table is Resources/Ui/strings.txt.
namespace ZB.Ui
{
    public static class Txt
    {
        static readonly Dictionary<string, string[]> table = new Dictionary<string, string[]>();
        static int lang = -1;                               // 0 English, 1 French

        public static bool French => Lang == 1;
        public static int Lang
        {
            get
            {
                if (lang < 0) lang = PlayerPrefs.GetInt("zb.lang", Application.systemLanguage == SystemLanguage.French ? 1 : 0);
                return lang;
            }
            set { lang = value; PlayerPrefs.SetInt("zb.lang", value); }
        }
        public static CultureInfo Culture => CultureInfo.GetCultureInfo(French ? "fr-FR" : "en-GB");

        static void Load()
        {
            var file = Resources.Load<TextAsset>("Ui/strings");
            foreach (var line in file.text.Split('\n'))
            {
                if (line.Length < 3 || line[0] == '#') continue;
                var c = line.TrimEnd('\r').Split('\t'); if (c.Length < 3) { Debug.LogWarning("strings: " + line); continue; }
                table[c[0]] = new[] { c[1].Replace("\\n", "\n"), Spaces(c[2].Replace("\\n", "\n")) };
            }
        }

        // French keeps a space before : ; ! ? % and inside quotes, and a line must never break there.
        public static string Spaces(string s)
        {
            return Regex.Replace(s, " (?=[:;!?%»×])|(?<=«) ", "\u00A0");
        }

        public static bool Has(string key) { if (table.Count == 0) Load(); return key != null && table.ContainsKey(key); }

        public static string T(string key)
        {
            if (Has(key)) return table[key][Lang];
            return key;
        }
        public static string T(string key, object a) { return string.Format(Culture, T(key), a); }
        public static string T(string key, object a, object b) { return string.Format(Culture, T(key), a, b); }

        // Text handed over by the game: a key of the table, "English||Français", or plain text.
        public static string Any(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            if (Has(s)) return T(s);
            int cut = s.IndexOf("||", System.StringComparison.Ordinal);
            return cut < 0 ? s : French ? Spaces(s.Substring(cut + 2)) : s.Substring(0, cut);
        }

        // A prompt: "key", "key|number" or "English||Français".
        public static string Prompt(string s)
        {
            int cut = s == null ? -1 : s.IndexOf('|'); if (cut < 0 || cut + 1 < s.Length && s[cut + 1] == '|' || !Has(s.Substring(0, cut))) return Any(s); return T(s.Substring(0, cut), s.Substring(cut + 1));
        }
        static readonly Regex number = new Regex(@"\d+(?:\.\d+)?", RegexOptions.CultureInvariant);

        // An upgrade's text. The numbers always come from the game's own sentence; the table only supplies the words around them.
        public static string CardName(Card c) { return Has("card." + c.id) ? T("card." + c.id) : Any(c.name); }
        public static string CardText(Card c)
        {
            string key = "card." + c.id + ".t", said = c.text ?? "";
            if (!French || said.Contains("||") || !Has(key)) return Any(said);
            var found = number.Matches(said); var args = new object[found.Count];
            for (int i = 0; i < args.Length; i++) args[i] = double.Parse(found[i].Value, CultureInfo.InvariantCulture).ToString("0.##", Culture);
            int slots = Regex.Matches(T(key), @"\{\d\}").Count;
            return slots == args.Length ? string.Format(T(key), args) : Any(said);
        }

        public static string Clock(float seconds)
        {
            int s = Mathf.Max(0, Mathf.CeilToInt(seconds)); return (s / 60) + ":" + (s % 60).ToString("00");
        }
        public static string Number(int n) { return n.ToString("N0", Culture).Replace('\u202F', '\u00A0'); }
    }
}
