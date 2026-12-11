using System;
using System.Collections.Generic;
using System.Globalization;

namespace Traceback.Core
{
    public enum JsonKind
    {
        Null,
        Bool,
        Number,
        String,
        Array,
        Object
    }

    public sealed class JsonNode
    {
        // String value, or the source text of a number.
        private readonly string _text;
        private readonly bool _bool;
        private readonly List<string> _keys;
        private readonly Dictionary<string, JsonNode> _map;
        private readonly List<JsonNode> _items;

        private JsonNode(JsonKind kind, string text, bool flag)
        {
            Kind = kind;
            _text = text;
            _bool = flag;

            if (kind == JsonKind.Object)
            {
                _keys = new List<string>();
                _map = new Dictionary<string, JsonNode>(StringComparer.Ordinal);
            }
            else if (kind == JsonKind.Array)
            {
                _items = new List<JsonNode>();
            }
        }

        public JsonKind Kind { get; private set; }

        public JsonNode this[string key]
        {
            get
            {
                JsonNode value;
                if (key == null || Kind != JsonKind.Object || !_map.TryGetValue(key, out value))
                {
                    throw new KeyNotFoundException("JSON key not found: " + key);
                }

                return value;
            }
        }

        public JsonNode this[int index]
        {
            get
            {
                RequireKind(JsonKind.Array);
                if (index < 0 || index >= _items.Count)
                {
                    throw new ArgumentOutOfRangeException("index");
                }

                return _items[index];
            }
        }

        public int Count
        {
            get
            {
                switch (Kind)
                {
                    case JsonKind.Array:
                        return _items.Count;
                    case JsonKind.Object:
                        return _keys.Count;
                    default:
                        return 0;
                }
            }
        }

        public IEnumerable<string> Keys
        {
            get
            {
                RequireKind(JsonKind.Object);
                return _keys.AsReadOnly();
            }
        }

        public IEnumerable<JsonNode> Items
        {
            get
            {
                RequireKind(JsonKind.Array);
                return _items.AsReadOnly();
            }
        }

        public bool TryGet(string key, out JsonNode value)
        {
            value = null;
            if (key == null || Kind != JsonKind.Object)
            {
                return false;
            }

            return _map.TryGetValue(key, out value);
        }

        public string AsString()
        {
            RequireKind(JsonKind.String);
            return _text;
        }

        public int AsInt()
        {
            long value = AsLong();
            if (value < int.MinValue || value > int.MaxValue)
            {
                throw new JsonException("Number is outside the int range: " + _text);
            }

            return (int)value;
        }

        public long AsLong()
        {
            RequireKind(JsonKind.Number);
            long value;
            if (!long.TryParse(_text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value))
            {
                throw new JsonException("Number is not an integer in the long range: " + _text);
            }

            return value;
        }

        public bool AsBool()
        {
            RequireKind(JsonKind.Bool);
            return _bool;
        }

        public double AsDouble()
        {
            RequireKind(JsonKind.Number);
            double value;
            if (!double.TryParse(_text, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
            {
                throw new JsonException("Number cannot be read as a double: " + _text);
            }

            return value;
        }

        public static JsonNode Obj()
        {
            return new JsonNode(JsonKind.Object, null, false);
        }

        public static JsonNode Arr()
        {
            return new JsonNode(JsonKind.Array, null, false);
        }

        public static JsonNode Str(string value)
        {
            if (value == null)
            {
                throw new ArgumentNullException("value");
            }

            return new JsonNode(JsonKind.String, value, false);
        }

        public static JsonNode Num(long value)
        {
            return new JsonNode(JsonKind.Number, value.ToString(CultureInfo.InvariantCulture), false);
        }

        public static JsonNode Num(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException("value", "JSON cannot represent NaN or infinity.");
            }

            return new JsonNode(JsonKind.Number, value.ToString("R", CultureInfo.InvariantCulture), false);
        }

        public static JsonNode Bool(bool value)
        {
            return new JsonNode(JsonKind.Bool, null, value);
        }

        public static JsonNode Null()
        {
            return new JsonNode(JsonKind.Null, null, false);
        }

        public JsonNode Set(string key, JsonNode value)
        {
            RequireKind(JsonKind.Object);
            if (key == null)
            {
                throw new ArgumentNullException("key");
            }

            if (value == null)
            {
                throw new ArgumentNullException("value");
            }

            if (!_map.ContainsKey(key))
            {
                _keys.Add(key);
            }

            _map[key] = value;
            return this;
        }

        public JsonNode Add(JsonNode item)
        {
            RequireKind(JsonKind.Array);
            if (item == null)
            {
                throw new ArgumentNullException("item");
            }

            _items.Add(item);
            return this;
        }

        internal static JsonNode FromNumberText(string text)
        {
            return new JsonNode(JsonKind.Number, text, false);
        }

        internal string NumberText
        {
            get
            {
                RequireKind(JsonKind.Number);
                return _text;
            }
        }

        private void RequireKind(JsonKind expected)
        {
            if (Kind != expected)
            {
                throw new JsonException("Expected JSON " + expected + " but found " + Kind + ".");
            }
        }
    }
}
