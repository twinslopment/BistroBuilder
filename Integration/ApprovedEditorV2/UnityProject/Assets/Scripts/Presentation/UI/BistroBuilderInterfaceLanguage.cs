using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

public static class BistroBuilderInterfaceLanguage
{
    private const string Preference = "BB.Options.InterfaceLanguage";
    private const string Folder = "BistroBuilder/UI/Localization/";
    private static readonly CultureInfo[] Cultures =
    {
        CultureInfo.GetCultureInfo("es-ES"), CultureInfo.GetCultureInfo("en-GB"),
        CultureInfo.GetCultureInfo("fr-FR"), CultureInfo.GetCultureInfo("de-DE")
    };
    private static readonly Regex Token = new Regex(@"\{\d+(?::[^}]+)?\}", RegexOptions.CultureInvariant);
    private static readonly Regex Word = new Regex(@"\p{L}{3,}", RegexOptions.CultureInvariant);
    private static readonly Dictionary<string, string> DynamicCache = new(StringComparer.Ordinal);
    private static Dictionary<string, string[]> phrases;
    private static Dictionary<string, List<Pattern>> patterns;
    private static int selected = -1;
    public static event Action Changed;

    public static int Selected => selected < 0
        ? selected = Mathf.Clamp(PlayerPrefs.GetInt(Preference, 0), 0, Cultures.Length - 1) : selected;
    public static CultureInfo Culture => Cultures[Selected];

    public static void Choose(int index)
    {
        if (index < 0 || index >= Cultures.Length || index == Selected) return;
        selected = index;
        DynamicCache.Clear();
        PlayerPrefs.SetInt(Preference, index);
        PlayerPrefs.Save();
        Changed?.Invoke();
    }

    internal static void UseSessionLanguage(int index)
    {
        selected = Mathf.Clamp(index, 0, Cultures.Length - 1);
        DynamicCache.Clear();
        Changed?.Invoke();
    }

    public static string Text(string source)
    {
        int language = Selected;
        if (language == 0 || string.IsNullOrWhiteSpace(source)) return source;
        Load();
        string key = source.Trim();
        if (phrases.TryGetValue(key, out var fields)) return KeepSpacing(source, key, fields[language]);
        if (DynamicCache.TryGetValue(source, out var cached)) return cached;
        if (DynamicCache.Count >= 2500) DynamicCache.Clear();
        string result = TranslateDynamic(key, language);
        return DynamicCache[source] = KeepSpacing(source, key, result);
    }

    public static string Format(string source, params object[] arguments) =>
        string.Format(Culture, Text(source), arguments);

    public static bool Matches(string query, params string[] fields)
    {
        if (string.IsNullOrWhiteSpace(query)) return true;
        string search = query.Trim();
        foreach (string field in fields)
        {
            if (string.IsNullOrEmpty(field)) continue;
            if (field.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (Selected != 0 && Culture.CompareInfo.IndexOf(Text(field), search,
                    CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0)
                return true;
        }
        if (fields.Length < 2) return false;
        if (string.Join(" ", fields).IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0) return true;
        return Selected != 0 && Culture.CompareInfo.IndexOf(string.Join(" ", Array.ConvertAll(fields, Text)),
            search, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
    }

    public static string[] Content(string[] options)
    {
        if (Selected == 0 || options == null) return options;
        return Array.ConvertAll(options, Text);
    }

    public static GUIContent Content(GUIContent content)
    {
        if (Selected == 0 || content == null) return content;
        return new GUIContent(Text(content.text), content.image, Text(content.tooltip));
    }

    public static GUIContent[] Content(GUIContent[] options)
    {
        if (Selected == 0 || options == null) return options;
        return Array.ConvertAll(options, Content);
    }

    public static string Content(string value) => Text(value);
    public static Texture Content(Texture image) => image;

    private static string KeepSpacing(string source, string trimmed, string result)
    {
        if (source.Length == trimmed.Length) return result;
        int offset = source.Length - source.TrimStart().Length;
        return source.Substring(0, offset) + result + source.Substring(offset + trimmed.Length);
    }

    private static string TranslateDynamic(string text, int language)
    {
        if (TryPattern(text, language, out string translated)) return translated;
        if (text.EndsWith("…", StringComparison.Ordinal))
            return TranslatePart(text[..^1], language) + "…";
        if (text.Length > 2 && text[1] == ' ' && (text[0] == '✓' || text[0] == '○' || text[0] == '•'))
            return text.Substring(0, 2) + TranslatePart(text.Substring(2), language);
        if (!text.Contains('\n') && !text.Contains(" · ")) return text;

        var result = new StringBuilder(text.Length);
        int start = 0;
        foreach (Match separator in Regex.Matches(text, "\n| · "))
        {
            result.Append(TranslatePart(text.Substring(start, separator.Index - start), language));
            result.Append(separator.Value);
            start = separator.Index + separator.Length;
        }
        result.Append(TranslatePart(text.Substring(start), language));
        return result.ToString();
    }

    private static string TranslatePart(string part, int language)
    {
        string key = part.Trim();
        if (phrases.TryGetValue(key, out var fields)) return KeepSpacing(part, key, fields[language]);
        return TryPattern(key, language, out var translated) ? KeepSpacing(part, key, translated) : part;
    }

    private static bool TryPattern(string value, int language, out string translated)
    {
        translated = value;
        Pattern best = null;
        Match bestMatch = null;
        foreach (Match word in Word.Matches(value))
        {
            if (!patterns.TryGetValue(word.Value, out var candidates)) continue;
            foreach (var candidate in candidates)
            {
                if (best != null && best.Weight >= candidate.Weight) break;
                if (value.Length <= candidate.Weight) continue;
                var match = candidate.Expression.Match(value);
                if (!match.Success) continue;
                best = candidate;
                bestMatch = match;
                break;
            }
        }
        if (best == null) return false;
        translated = Token.Replace(best.Fields[language], token =>
        {
            string key = token.Value.Substring(1, token.Value.Length - 2).Split(':')[0];
            string current = bestMatch.Groups["p" + key].Value;
            return phrases.TryGetValue(current, out var fields) ? fields[language] : current;
        });
        return true;
    }

    private static void Load()
    {
        if (phrases != null) return;
        phrases = new Dictionary<string, string[]>(StringComparer.Ordinal);
        patterns = new Dictionary<string, List<Pattern>>(StringComparer.Ordinal);
        Read(Folder + "game", fields => phrases[fields[0]] = fields);
        // Keep the hand-written Ivory and Options copy as the source for existing strings.
        Read("BistroBuilder/UI/Opciones/interface-languages", fields => phrases[fields[0]] = fields);
        Read(Folder + "review", fields => phrases[fields[0]] = fields);
        Read(Folder + "formats", fields =>
        {
            string source = fields[0];
            if (phrases.TryGetValue(source, out var curated)) fields = curated;
            var candidate = Pattern.Create(fields);
            if (candidate == null) return;
            if (!patterns.TryGetValue(candidate.Anchor, out var bucket))
                patterns.Add(candidate.Anchor, bucket = new List<Pattern>());
            bucket.Add(candidate);
        });
        foreach (var bucket in patterns.Values)
            bucket.Sort((a, b) => b.Weight.CompareTo(a.Weight));
    }

    private static void Read(string path, Action<string[]> use)
    {
        var file = Resources.Load<TextAsset>(path);
        if (file == null) return;
        foreach (string line in file.text.Split('\n'))
        {
            var fields = line.TrimEnd('\r').Split('\t');
            if (fields.Length != Cultures.Length) continue;
            for (int i = 0; i < fields.Length; i++)
                fields[i] = fields[i].Replace("\\n", "\n").Replace("\\t", "\t");
            use(fields);
        }
    }

    private sealed class Pattern
    {
        public string[] Fields { get; private set; }
        public Regex Expression { get; private set; }
        public string Anchor { get; private set; }
        public int Weight { get; private set; }

        public static Pattern Create(string[] fields)
        {
            string source = fields[0];
            var slots = Token.Matches(source);
            if (slots.Count == 0) return null;
            var anchor = Word.Matches(Token.Replace(source, " ")).Cast<Match>()
                .OrderByDescending(word => word.Length).FirstOrDefault();
            if (anchor == null) return null;
            var pattern = new StringBuilder(@"\A");
            var names = new HashSet<string>();
            int start = 0, weight = 0;
            foreach (Match slot in slots)
            {
                var literal = source.Substring(start, slot.Index - start);
                pattern.Append(Regex.Escape(literal));
                weight += literal.Length;
                string group = "p" + slot.Value.Substring(1, slot.Length - 2).Split(':')[0];
                pattern.Append(names.Add(group) ? "(?<" + group + @">[^\r\n]+?)" : @"\k<" + group + ">");
                start = slot.Index + slot.Length;
            }
            pattern.Append(Regex.Escape(source.Substring(start))).Append(@"\z");
            return new Pattern
            {
                Fields = fields,
                Anchor = anchor.Value,
                Weight = weight + source.Length - start,
                Expression = new Regex(pattern.ToString(), RegexOptions.CultureInvariant)
            };
        }
    }
}

