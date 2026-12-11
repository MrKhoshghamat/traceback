using System;
using System.Collections.Generic;
using System.Globalization;

namespace Traceback.Core
{
    // Player-facing text for every language. Format: {"en": {"key": "text", ...}, "fa": {...}}.
    public sealed class TextCatalog
    {
        private const string Fallback = "en";

        private readonly List<string> _languages;
        private readonly Dictionary<string, Dictionary<string, string>> _texts;

        private TextCatalog(List<string> languages, Dictionary<string, Dictionary<string, string>> texts)
        {
            _languages = languages;
            _texts = texts;
        }

        public IReadOnlyList<string> Languages
        {
            get { return _languages.AsReadOnly(); }
        }

        public static TextCatalog Load(string json)
        {
            JsonNode root = Json.Parse(json);
            if (root.Kind != JsonKind.Object)
            {
                throw new ContentException("Text catalog root must be an object.");
            }

            var languages = new List<string>();
            var texts = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);
            foreach (string lang in root.Keys)
            {
                JsonNode langNode = root[lang];
                if (langNode.Kind != JsonKind.Object)
                {
                    throw new ContentException("Text catalog language '" + lang + "' must be an object.");
                }

                var map = new Dictionary<string, string>(StringComparer.Ordinal);
                foreach (string key in langNode.Keys)
                {
                    JsonNode value = langNode[key];
                    if (value.Kind != JsonKind.String)
                    {
                        throw new ContentException("Text catalog value '" + lang + "." + key + "' must be a string.");
                    }

                    map[key] = value.AsString();
                }

                languages.Add(lang);
                texts[lang] = map;
            }

            return new TextCatalog(languages, texts);
        }

        public bool Has(string lang, string key)
        {
            Dictionary<string, string> map;
            return lang != null && key != null && _texts.TryGetValue(lang, out map) && map.ContainsKey(key);
        }

        public string Get(string lang, string key, params object[] args)
        {
            string text;
            if (!TryFind(lang, key, out text) && !TryFind(Fallback, key, out text))
            {
                return "[" + key + "]";
            }

            if (args != null && args.Length > 0)
            {
                return string.Format(CultureInfo.InvariantCulture, text, args);
            }

            return text;
        }

        public IReadOnlyList<string> MissingKeys(string lang)
        {
            var missing = new List<string>();
            Dictionary<string, string> en;
            if (!_texts.TryGetValue(Fallback, out en))
            {
                return missing.AsReadOnly();
            }

            Dictionary<string, string> target;
            _texts.TryGetValue(lang ?? string.Empty, out target);
            foreach (string key in en.Keys)
            {
                if (target == null || !target.ContainsKey(key))
                {
                    missing.Add(key);
                }
            }

            missing.Sort(StringComparer.Ordinal);
            return missing.AsReadOnly();
        }

        private bool TryFind(string lang, string key, out string text)
        {
            text = null;
            Dictionary<string, string> map;
            return lang != null && key != null && _texts.TryGetValue(lang, out map) && map.TryGetValue(key, out text);
        }
    }
}
