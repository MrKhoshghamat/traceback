using System;
using System.Globalization;
using System.Text;

namespace Traceback.Core
{
    public static class Json
    {
        private const int MaxDepth = 256;

        public static JsonNode Parse(string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException("text");
            }

            Parser parser = new Parser(text);
            parser.SkipWhitespace();
            JsonNode root = parser.ParseValue(0);
            parser.SkipWhitespace();
            if (!parser.AtEnd)
            {
                throw parser.Error("Unexpected characters after the JSON value");
            }

            return root;
        }

        public static string Write(JsonNode node)
        {
            if (node == null)
            {
                throw new ArgumentNullException("node");
            }

            StringBuilder sb = new StringBuilder();
            WriteNode(node, sb);
            return sb.ToString();
        }

        private static void WriteNode(JsonNode node, StringBuilder sb)
        {
            switch (node.Kind)
            {
                case JsonKind.Null:
                    sb.Append("null");
                    break;
                case JsonKind.Bool:
                    sb.Append(node.AsBool() ? "true" : "false");
                    break;
                case JsonKind.Number:
                    sb.Append(node.NumberText);
                    break;
                case JsonKind.String:
                    WriteString(node.AsString(), sb);
                    break;
                case JsonKind.Array:
                    {
                        sb.Append('[');
                        bool first = true;
                        foreach (JsonNode item in node.Items)
                        {
                            if (!first)
                            {
                                sb.Append(',');
                            }

                            first = false;
                            WriteNode(item, sb);
                        }

                        sb.Append(']');
                        break;
                    }
                case JsonKind.Object:
                    {
                        sb.Append('{');
                        bool first = true;
                        foreach (string key in node.Keys)
                        {
                            if (!first)
                            {
                                sb.Append(',');
                            }

                            first = false;
                            WriteString(key, sb);
                            sb.Append(':');
                            WriteNode(node[key], sb);
                        }

                        sb.Append('}');
                        break;
                    }
                default:
                    throw new JsonException("Unknown JSON kind: " + node.Kind);
            }
        }

        private static void WriteString(string value, StringBuilder sb)
        {
            sb.Append('"');
            foreach (char c in value)
            {
                switch (c)
                {
                    case '"':
                        sb.Append("\\\"");
                        break;
                    case '\\':
                        sb.Append("\\\\");
                        break;
                    case '\b':
                        sb.Append("\\b");
                        break;
                    case '\f':
                        sb.Append("\\f");
                        break;
                    case '\n':
                        sb.Append("\\n");
                        break;
                    case '\r':
                        sb.Append("\\r");
                        break;
                    case '\t':
                        sb.Append("\\t");
                        break;
                    default:
                        if (c < 0x20)
                        {
                            sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            sb.Append(c);
                        }

                        break;
                }
            }

            sb.Append('"');
        }

        private sealed class Parser
        {
            private readonly string _s;
            private int _pos;

            public Parser(string s)
            {
                _s = s;
                _pos = 0;
            }

            public bool AtEnd
            {
                get { return _pos >= _s.Length; }
            }

            public JsonException Error(string message)
            {
                return new JsonException(message + " at position " + _pos + ".");
            }

            public void SkipWhitespace()
            {
                while (_pos < _s.Length)
                {
                    char c = _s[_pos];
                    if (c == ' ' || c == '\t' || c == '\n' || c == '\r')
                    {
                        _pos++;
                    }
                    else
                    {
                        break;
                    }
                }
            }

            public JsonNode ParseValue(int depth)
            {
                if (AtEnd)
                {
                    throw Error("Unexpected end of input");
                }

                char c = _s[_pos];
                switch (c)
                {
                    case '{':
                        return ParseObject(depth + 1);
                    case '[':
                        return ParseArray(depth + 1);
                    case '"':
                        return JsonNode.Str(ParseString());
                    case 't':
                        ExpectLiteral("true");
                        return JsonNode.Bool(true);
                    case 'f':
                        ExpectLiteral("false");
                        return JsonNode.Bool(false);
                    case 'n':
                        ExpectLiteral("null");
                        return JsonNode.Null();
                    default:
                        if (c == '-' || IsDigit(c))
                        {
                            return ParseNumber();
                        }

                        throw Error("Unexpected character '" + c + "'");
                }
            }

            private JsonNode ParseObject(int depth)
            {
                if (depth > MaxDepth)
                {
                    throw Error("Nesting is deeper than " + MaxDepth + " levels");
                }

                _pos++;
                JsonNode obj = JsonNode.Obj();
                SkipWhitespace();
                if (!AtEnd && _s[_pos] == '}')
                {
                    _pos++;
                    return obj;
                }

                while (true)
                {
                    SkipWhitespace();
                    if (AtEnd || _s[_pos] != '"')
                    {
                        throw Error("Expected a string key in object");
                    }

                    string key = ParseString();
                    SkipWhitespace();
                    if (AtEnd || _s[_pos] != ':')
                    {
                        throw Error("Expected ':' after object key");
                    }

                    _pos++;
                    SkipWhitespace();
                    JsonNode value = ParseValue(depth);
                    JsonNode existing;
                    if (obj.TryGet(key, out existing))
                    {
                        throw Error("Duplicate object key '" + key + "'");
                    }

                    obj.Set(key, value);

                    SkipWhitespace();
                    if (AtEnd)
                    {
                        throw Error("Unterminated object");
                    }

                    if (_s[_pos] == ',')
                    {
                        _pos++;
                        continue;
                    }

                    if (_s[_pos] == '}')
                    {
                        _pos++;
                        return obj;
                    }

                    throw Error("Expected ',' or '}' in object");
                }
            }

            private JsonNode ParseArray(int depth)
            {
                if (depth > MaxDepth)
                {
                    throw Error("Nesting is deeper than " + MaxDepth + " levels");
                }

                _pos++;
                JsonNode arr = JsonNode.Arr();
                SkipWhitespace();
                if (!AtEnd && _s[_pos] == ']')
                {
                    _pos++;
                    return arr;
                }

                while (true)
                {
                    SkipWhitespace();
                    arr.Add(ParseValue(depth));
                    SkipWhitespace();
                    if (AtEnd)
                    {
                        throw Error("Unterminated array");
                    }

                    if (_s[_pos] == ',')
                    {
                        _pos++;
                        continue;
                    }

                    if (_s[_pos] == ']')
                    {
                        _pos++;
                        return arr;
                    }

                    throw Error("Expected ',' or ']' in array");
                }
            }

            private string ParseString()
            {
                _pos++;
                StringBuilder sb = new StringBuilder();
                while (true)
                {
                    if (AtEnd)
                    {
                        throw Error("Unterminated string");
                    }

                    char c = _s[_pos];
                    if (c == '"')
                    {
                        _pos++;
                        return sb.ToString();
                    }

                    if (c < 0x20)
                    {
                        throw Error("Unescaped control character in string");
                    }

                    if (c != '\\')
                    {
                        sb.Append(c);
                        _pos++;
                        continue;
                    }

                    _pos++;
                    if (AtEnd)
                    {
                        throw Error("Unterminated escape sequence");
                    }

                    char e = _s[_pos];
                    _pos++;
                    switch (e)
                    {
                        case '"':
                            sb.Append('"');
                            break;
                        case '\\':
                            sb.Append('\\');
                            break;
                        case '/':
                            sb.Append('/');
                            break;
                        case 'b':
                            sb.Append('\b');
                            break;
                        case 'f':
                            sb.Append('\f');
                            break;
                        case 'n':
                            sb.Append('\n');
                            break;
                        case 'r':
                            sb.Append('\r');
                            break;
                        case 't':
                            sb.Append('\t');
                            break;
                        case 'u':
                            // Surrogate pairs come out as two UTF-16 code units, which is the same as the source text.
                            sb.Append(ParseHex4());
                            break;
                        default:
                            _pos--;
                            throw Error("Invalid escape sequence '\\" + e + "'");
                    }
                }
            }

            private char ParseHex4()
            {
                if (_pos + 4 > _s.Length)
                {
                    throw Error("Incomplete \\u escape");
                }

                int value = 0;
                for (int i = 0; i < 4; i++)
                {
                    int digit = HexValue(_s[_pos + i]);
                    if (digit < 0)
                    {
                        throw Error("Invalid hex digit in \\u escape");
                    }

                    value = (value << 4) | digit;
                }

                _pos += 4;
                return (char)value;
            }

            private JsonNode ParseNumber()
            {
                int start = _pos;
                if (_s[_pos] == '-')
                {
                    _pos++;
                }

                if (AtEnd)
                {
                    throw Error("Invalid number");
                }

                if (_s[_pos] == '0')
                {
                    _pos++;
                }
                else if (IsDigit(_s[_pos]))
                {
                    while (!AtEnd && IsDigit(_s[_pos]))
                    {
                        _pos++;
                    }
                }
                else
                {
                    throw Error("Invalid number");
                }

                if (!AtEnd && _s[_pos] == '.')
                {
                    _pos++;
                    if (AtEnd || !IsDigit(_s[_pos]))
                    {
                        throw Error("Digit expected after decimal point");
                    }

                    while (!AtEnd && IsDigit(_s[_pos]))
                    {
                        _pos++;
                    }
                }

                if (!AtEnd && (_s[_pos] == 'e' || _s[_pos] == 'E'))
                {
                    _pos++;
                    if (!AtEnd && (_s[_pos] == '+' || _s[_pos] == '-'))
                    {
                        _pos++;
                    }

                    if (AtEnd || !IsDigit(_s[_pos]))
                    {
                        throw Error("Digit expected in exponent");
                    }

                    while (!AtEnd && IsDigit(_s[_pos]))
                    {
                        _pos++;
                    }
                }

                return JsonNode.FromNumberText(_s.Substring(start, _pos - start));
            }

            private void ExpectLiteral(string literal)
            {
                if (_pos + literal.Length > _s.Length
                    || string.CompareOrdinal(_s, _pos, literal, 0, literal.Length) != 0)
                {
                    throw Error("Invalid literal");
                }

                _pos += literal.Length;
            }

            private static bool IsDigit(char c)
            {
                return c >= '0' && c <= '9';
            }

            private static int HexValue(char c)
            {
                if (c >= '0' && c <= '9')
                {
                    return c - '0';
                }

                if (c >= 'a' && c <= 'f')
                {
                    return c - 'a' + 10;
                }

                if (c >= 'A' && c <= 'F')
                {
                    return c - 'A' + 10;
                }

                return -1;
            }
        }
    }
}
