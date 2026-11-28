using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;

namespace Whisper.Presentation
{
    public enum GameLanguage { SimplifiedChinese, English }

    /// <summary>Translate at the display boundary. Story IDs, saves and exact voice keys stay stable.</summary>
    public static class GameLocalization
    {
        [Serializable] private sealed class Document { public Entry[] entries; }
        [Serializable] private sealed class Entry { public string source, text; }
        private sealed class Node
        {
            public readonly Dictionary<char, Node> Children = new();
            public string Text;
        }
        private sealed class Template
        {
            public Regex Pattern;
            public string Text;
            public int LiteralLength;
        }
        private sealed class Preprocessor : ITextPreprocessor
        {
            public string PreprocessText(string text) => Present(text);
        }

        public static readonly ITextPreprocessor TextPreprocessor = new Preprocessor();
        private static readonly Regex Placeholder = new(@"\{(\d+)(?:[^{}]*)\}");
        private static Dictionary<string, string> _english;
        private static readonly Dictionary<string, string> Cache = new(StringComparer.Ordinal);
        private static readonly List<Template> Templates = new();
        private static Node _root;
        public static event Action Changed;
        internal static event Action TextMaskChanged;
        private static UnityEngine.Object _maskOwner;

        internal static string Present(string text)
        {
            var translated = Translate(text);
            return _maskOwner != null ? SanFeedbackModel.ObscureText(translated) : translated;
        }

        internal static void UpdateSanText(UnityEngine.Object owner, bool masked)
        {
            if (masked && _maskOwner != owner)
            {
                _maskOwner = owner;
                TextMaskChanged?.Invoke();
            }
            else if (!masked && _maskOwner == owner)
            {
                _maskOwner = null;
                TextMaskChanged?.Invoke();
            }
        }
        public static GameLanguage Language => PresentationSettings.Language;
        public static bool IsEnglish => Language == GameLanguage.English;
        public static string LanguageName => IsEnglish ? "English" : "简体中文";
        public static int EntryCount { get { EnsureLoaded(); return _english.Count; } }

        internal static void NotifyChanged()
        {
            Cache.Clear();
            Changed?.Invoke();
        }

        public static void Bind(TMP_Text label)
        {
            label.textPreprocessor = TextPreprocessor;
            if (label.GetComponent<LocalizedText>() == null) label.gameObject.AddComponent<LocalizedText>();
        }

        public static string Translate(string source)
        {
            if (string.IsNullOrEmpty(source) || !IsEnglish) return source ?? "";
            EnsureLoaded();
            if (Cache.TryGetValue(source, out var cached)) return cached;
            var translated = TranslateEnglish(source, 0);
            // Dynamic counters are bounded; do not accumulate a whole session's unique status strings.
            if (Cache.Count >= 2048) Cache.Clear();
            Cache[source] = translated;
            return translated;
        }

        public static string Format(string source, params object[] arguments)
        {
            var localized = new object[arguments.Length];
            for (var i = 0; i < arguments.Length; i++)
                localized[i] = arguments[i] is string value ? Translate(value) : arguments[i];
            return string.Format(CultureInfo.InvariantCulture, Translate(source), localized);
        }

        private static string TranslateEnglish(string source, int depth)
        {
            if (_english.TryGetValue(source, out var exact)) return exact;
            if (!ContainsChinese(source) || depth > 8) return source;
            foreach (var template in Templates)
            {
                var match = template.Pattern.Match(source);
                if (!match.Success) continue;
                return Placeholder.Replace(template.Text, placeholder =>
                {
                    var group = match.Groups["p" + placeholder.Groups[1].Value];
                    return group.Success ? TranslateEnglish(group.Value, depth + 1) : placeholder.Value;
                });
            }
            if (source.IndexOf('\n') >= 0)
            {
                var lines = source.Split('\n');
                for (var i = 0; i < lines.Length; i++) lines[i] = TranslateEnglish(lines[i], depth + 1);
                return string.Join("\n", lines);
            }
            var output = new StringBuilder(source.Length * 2);
            for (var start = 0; start < source.Length;)
            {
                var node = _root;
                string replacement = null;
                var end = start;
                for (var cursor = start; cursor < source.Length && node.Children.TryGetValue(source[cursor], out node); cursor++)
                    if (node.Text != null) { replacement = node.Text; end = cursor + 1; }
                if (replacement == null) { output.Append(source[start++]); continue; }
                if (output.Length > 0 && replacement.Length > 0 && IsWord(output[output.Length - 1]) && IsWord(replacement[0]))
                    output.Append(' ');
                output.Append(replacement);
                if (replacement.Length > 0 && end < source.Length && IsWord(replacement[replacement.Length - 1]) && IsWord(source[end]))
                    output.Append(' ');
                start = end;
            }
            return output.ToString().Replace("：", ": ").Replace("，", ", ").Replace("。", ".")
                .Replace("（", " (").Replace("）", ")").Replace("／", "/").Replace("？", "?").Replace("！", "!");
        }

        private static bool IsWord(char value) => value < 128 && char.IsLetterOrDigit(value);
        public static bool ContainsChinese(string value)
        {
            if (value == null) return false;
            foreach (var character in value) if (character >= '\u3400' && character <= '\u9fff') return true;
            return false;
        }

        private static void EnsureLoaded()
        {
            if (_english != null) return;
            _english = new Dictionary<string, string>(StringComparer.Ordinal);
            _root = new Node();
            foreach (var resource in new[] { "Localization/en_narrative", "Localization/en_ui", "Localization/en_extra", "Localization/en_bestiary" })
            {
                var asset = Resources.Load<TextAsset>(resource);
                if (asset == null) continue;
                var document = JsonUtility.FromJson<Document>(asset.text);
                if (document?.entries == null) continue;
                foreach (var entry in document.entries)
                {
                    if (string.IsNullOrEmpty(entry.source) || entry.text == null) continue;
                    if (_english.TryGetValue(entry.source, out var previous) && previous != entry.text)
                        Debug.LogWarning("Conflicting English translation: " + entry.source);
                    _english[entry.source] = entry.text;
                }
            }
            foreach (var entry in _english)
            {
                var placeholders = Placeholder.Matches(entry.Key);
                if (placeholders.Count > 0)
                {
                    var pattern = new StringBuilder("\\A");
                    var used = new HashSet<string>();
                    var position = 0;
                    var literalLength = 0;
                    foreach (Match placeholder in placeholders)
                    {
                        var literal = entry.Key.Substring(position, placeholder.Index - position);
                        pattern.Append(Regex.Escape(literal));
                        literalLength += literal.Length;
                        var name = "p" + placeholder.Groups[1].Value;
                        pattern.Append(used.Add(name) ? "(?<" + name + ">[^\\r\\n]*?)" : "\\k<" + name + ">");
                        position = placeholder.Index + placeholder.Length;
                    }
                    pattern.Append(Regex.Escape(entry.Key.Substring(position))).Append("\\z");
                    literalLength += entry.Key.Length - position;
                    if (literalLength > 0) Templates.Add(new Template
                    {
                        Pattern = new Regex(pattern.ToString(), RegexOptions.Singleline | RegexOptions.CultureInvariant,
                            TimeSpan.FromMilliseconds(50)), Text = entry.Value, LiteralLength = literalLength
                    });
                    continue;
                }
                if (!ContainsChinese(entry.Key)) continue;
                var node = _root;
                foreach (var character in entry.Key)
                {
                    if (!node.Children.TryGetValue(character, out var next)) node.Children[character] = next = new Node();
                    node = next;
                }
                node.Text = entry.Value;
            }
            Templates.Sort((a, b) => b.LiteralLength.CompareTo(a.LiteralLength));
        }
    }

    /// <summary>Refresh existing and inactive labels without replacing their original story text.</summary>
    public sealed class LocalizedText : MonoBehaviour
    {
        private TMP_Text _label;
        private void Awake() { _label = GetComponent<TMP_Text>(); }
        private void OnEnable()
        {
            GameLocalization.Changed += Refresh;
            GameLocalization.TextMaskChanged += Refresh;
            Refresh();
        }
        private void OnDisable()
        {
            GameLocalization.Changed -= Refresh;
            GameLocalization.TextMaskChanged -= Refresh;
        }
        private void Refresh()
        {
            if (_label == null) return;
            _label.havePropertiesChanged = true;
            _label.SetAllDirty();
            _label.ForceMeshUpdate(forceTextReparsing: true);
        }
    }
}
