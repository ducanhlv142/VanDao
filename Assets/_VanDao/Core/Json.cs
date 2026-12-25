using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace VanDao.Core
{
    public sealed class DataException : Exception
    {
        public DataException(string message) : base(message) { }
    }

    /// <summary>Small strict JSON reader/writer. Values: null, bool, double, string, List, Dictionary.</summary>
    public static class Json
    {
        public static object Parse(string text)
        {
            var p = new Parser(text ?? throw new DataException("JSON: no text"));
            object v = p.Value(0);
            p.End();
            return v;
        }

        public static string Write(object value)
        {
            var sb = new StringBuilder();
            WriteValue(sb, value, 0);
            return sb.ToString();
        }

        static void WriteValue(StringBuilder sb, object v, int indent)
        {
            switch (v)
            {
                case null: sb.Append("null"); break;
                case bool b: sb.Append(b ? "true" : "false"); break;
                case string s: WriteString(sb, s); break;
                case float f: WriteNumber(sb, f, f.ToString("R", CultureInfo.InvariantCulture)); break;
                case double d: WriteNumber(sb, d, d.ToString("R", CultureInfo.InvariantCulture)); break;
                case int i: sb.Append(i.ToString(CultureInfo.InvariantCulture)); break;
                case long l: sb.Append(l.ToString(CultureInfo.InvariantCulture)); break;
                case IDictionary<string, object> map:
                    if (map.Count == 0) { sb.Append("{}"); break; }
                    sb.Append("{\n");
                    int n = 0;
                    foreach (var kv in map)
                    {
                        sb.Append(' ', (indent + 1) * 2);
                        WriteString(sb, kv.Key);
                        sb.Append(": ");
                        WriteValue(sb, kv.Value, indent + 1);
                        sb.Append(++n < map.Count ? ",\n" : "\n");
                    }
                    sb.Append(' ', indent * 2).Append('}');
                    break;
                case IList<object> list:
                    if (list.Count == 0) { sb.Append("[]"); break; }
                    sb.Append("[\n");
                    for (int k = 0; k < list.Count; k++)
                    {
                        sb.Append(' ', (indent + 1) * 2);
                        WriteValue(sb, list[k], indent + 1);
                        sb.Append(k + 1 < list.Count ? ",\n" : "\n");
                    }
                    sb.Append(' ', indent * 2).Append(']');
                    break;
                default: throw new DataException("JSON: cannot write " + v.GetType().Name);
            }
        }

        static void WriteNumber(StringBuilder sb, double d, string text)
        {
            if (double.IsNaN(d) || double.IsInfinity(d)) throw new DataException("JSON: number is not finite");
            sb.Append(text);
        }

        static void WriteString(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (char c in s)
            {
                if (c == '"' || c == '\\') sb.Append('\\').Append(c);
                else if (c < 32) sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                else sb.Append(c);
            }
            sb.Append('"');
        }

        sealed class Parser
        {
            readonly string s;
            int i;
            public Parser(string text) { s = text; if (s.Length > 0 && s[0] == '\uFEFF') i = 1; }

            DataException Fail(string why) => new DataException("JSON: " + why + " at character " + i);
            void Space() { while (i < s.Length && (s[i] == ' ' || s[i] == '\t' || s[i] == '\r' || s[i] == '\n')) i++; }
            public void End() { Space(); if (i != s.Length) throw Fail("unexpected trailing text"); }
            void Expect(string word)
            {
                if (string.CompareOrdinal(s, i, word, 0, word.Length) != 0) throw Fail("expected " + word);
                i += word.Length;
            }

            public object Value(int depth)
            {
                if (depth > 64) throw Fail("nested too deeply");
                Space();
                if (i >= s.Length) throw Fail("unexpected end");
                char c = s[i];
                if (c == '{')
                {
                    i++;
                    var map = new Dictionary<string, object>();
                    Space();
                    if (i < s.Length && s[i] == '}') { i++; return map; }
                    while (true)
                    {
                        Space();
                        string key = Str();
                        Space();
                        Expect(":");
                        if (map.ContainsKey(key)) throw Fail("duplicate field '" + key + "'");
                        map[key] = Value(depth + 1);
                        Space();
                        if (i < s.Length && s[i] == ',') { i++; continue; }
                        Expect("}");
                        return map;
                    }
                }
                if (c == '[')
                {
                    i++;
                    var list = new List<object>();
                    Space();
                    if (i < s.Length && s[i] == ']') { i++; return list; }
                    while (true)
                    {
                        list.Add(Value(depth + 1));
                        Space();
                        if (i < s.Length && s[i] == ',') { i++; continue; }
                        Expect("]");
                        return list;
                    }
                }
                if (c == '"') return Str();
                if (c == 't') { Expect("true"); return true; }
                if (c == 'f') { Expect("false"); return false; }
                if (c == 'n') { Expect("null"); return null; }
                int start = i;
                while (i < s.Length && "+-.eE0123456789".IndexOf(s[i]) >= 0) i++;
                if (i == start || !double.TryParse(s.Substring(start, i - start), NumberStyles.Float, CultureInfo.InvariantCulture, out double d)
                    || double.IsInfinity(d) || double.IsNaN(d)) throw Fail("bad number");
                return d;
            }

            string Str()
            {
                Expect("\"");
                var sb = new StringBuilder();
                while (true)
                {
                    if (i >= s.Length) throw Fail("unterminated string");
                    char c = s[i++];
                    if (c == '"') return sb.ToString();
                    if (c < 32) throw Fail("control character in string");
                    if (c != '\\') { sb.Append(c); continue; }
                    if (i >= s.Length) throw Fail("unterminated escape");
                    c = s[i++];
                    switch (c)
                    {
                        case 'n': sb.Append('\n'); break;
                        case 't': sb.Append('\t'); break;
                        case 'r': sb.Append('\r'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case '"': case '\\': case '/': sb.Append(c); break;
                        case 'u':
                            if (i + 4 > s.Length || !ushort.TryParse(s.Substring(i, 4), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out ushort u)) throw Fail("bad escape");
                            sb.Append((char)u); i += 4; break;
                        default: throw Fail("bad escape");
                    }
                }
            }
        }
    }

    /// <summary>Typed access to one JSON object. Done() rejects fields nobody asked for.</summary>
    public sealed class JsonObject
    {
        readonly Dictionary<string, object> map;
        readonly HashSet<string> used = new HashSet<string>();
        public string Where { get; }

        public JsonObject(object value, string where)
        {
            Where = where;
            map = value as Dictionary<string, object> ?? throw new DataException(where + ": expected an object");
        }

        object Get(string key)
        {
            used.Add(key);
            return map.TryGetValue(key, out object v) ? v : throw new DataException(Where + "." + key + ": missing");
        }

        /// <summary>Marks a field as known without reading it, for fields that may be null.</summary>
        public IEnumerable<string> Keys => map.Keys;
        public void Ignore(string key) => used.Add(key);
        public bool IsNull(string key) => map.TryGetValue(key, out object v) && v == null;
        public string StringOrNull(string key) { if (!IsNull(key)) return String(key); used.Add(key); return null; }
        /// <summary>True when an optional field is there. It still has to be read, or Done() complains.</summary>
        public bool Has(string key) => map.ContainsKey(key);
        public JsonObject Object(string key) => new JsonObject(Get(key), Where + "." + key);
        public List<object> List(string key) => Get(key) as List<object> ?? throw new DataException(Where + "." + key + ": expected a list");
        public string String(string key) => Get(key) as string ?? throw new DataException(Where + "." + key + ": expected text");
        public bool Bool(string key) => Get(key) is bool b ? b : throw new DataException(Where + "." + key + ": expected true or false");

        public float Float(string key, float min, float max)
        {
            if (!(Get(key) is double d)) throw new DataException(Where + "." + key + ": expected a number");
            if (d < min || d > max) throw new DataException(FormattableString.Invariant($"{Where}.{key}: {d} is outside {min}..{max}"));
            return (float)d;
        }

        public long Long(string key, long min, long max)
        {
            if (!(Get(key) is double d) || d != Math.Floor(d)) throw new DataException(Where + "." + key + ": expected a whole number");
            if (d < min || d > max) throw new DataException(FormattableString.Invariant($"{Where}.{key}: {d} is outside {min}..{max}"));
            return (long)d;
        }

        public int Int(string key, int min, int max) => (int)Long(key, min, max);

        public void Done()
        {
            foreach (string k in map.Keys)
                if (!used.Contains(k)) throw new DataException(Where + "." + k + ": field is not allowed here");
        }
    }
}
