using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>Just enough JSON for the game bridge: objects become dictionaries, arrays lists, numbers doubles. Written
    /// here so the bridge needs nothing from outside the game.</summary>
    public static class BridgeJson
    {
        // ---- Reading.
        public static object Parse(string text)
        {
            int at = 0;
            object value = Value(text, ref at);
            Space(text, ref at);
            if (at != text.Length) throw new FormatException("Unexpected text after the JSON at " + at);
            return value;
        }
        static void Space(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }
        static object Value(string s, ref int i)
        {
            Space(s, ref i);
            if (i >= s.Length) throw new FormatException("The JSON ends early");
            char c = s[i];
            if (c == '{')
            {
                var obj = new Dictionary<string, object>();
                i++; Space(s, ref i);
                if (i < s.Length && s[i] == '}') { i++; return obj; }
                while (true)
                {
                    Space(s, ref i);
                    string key = Text(s, ref i);
                    Space(s, ref i);
                    if (i >= s.Length || s[i] != ':') throw new FormatException("Expected : at " + i);
                    i++;
                    obj[key] = Value(s, ref i);
                    Space(s, ref i);
                    if (i < s.Length && s[i] == ',') { i++; continue; }
                    if (i < s.Length && s[i] == '}') { i++; return obj; }
                    throw new FormatException("Expected , or } at " + i);
                }
            }
            if (c == '[')
            {
                var list = new List<object>();
                i++; Space(s, ref i);
                if (i < s.Length && s[i] == ']') { i++; return list; }
                while (true)
                {
                    list.Add(Value(s, ref i));
                    Space(s, ref i);
                    if (i < s.Length && s[i] == ',') { i++; continue; }
                    if (i < s.Length && s[i] == ']') { i++; return list; }
                    throw new FormatException("Expected , or ] at " + i);
                }
            }
            if (c == '"') return Text(s, ref i);
            if (Word(s, ref i, "true")) return true;
            if (Word(s, ref i, "false")) return false;
            if (Word(s, ref i, "null")) return null;
            int start = i;
            while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
            if (start == i) throw new FormatException("Unexpected " + c + " at " + i);
            return double.Parse(s.Substring(start, i - start), NumberStyles.Float, CultureInfo.InvariantCulture);
        }
        static bool Word(string s, ref int i, string word)
        {
            if (string.CompareOrdinal(s, i, word, 0, word.Length) != 0) return false;
            i += word.Length;
            return true;
        }
        static string Text(string s, ref int i)
        {
            if (i >= s.Length || s[i] != '"') throw new FormatException("Expected a string at " + i);
            i++;
            var b = new StringBuilder();
            while (i < s.Length)
            {
                char c = s[i++];
                if (c == '"') return b.ToString();
                if (c != '\\') { b.Append(c); continue; }
                if (i >= s.Length) break;
                char e = s[i++];
                switch (e)
                {
                    case 'n': b.Append('\n'); break;
                    case 't': b.Append('\t'); break;
                    case 'r': b.Append('\r'); break;
                    case 'b': b.Append('\b'); break;
                    case 'f': b.Append('\f'); break;
                    case 'u': b.Append((char)int.Parse(s.Substring(i, 4), NumberStyles.HexNumber)); i += 4; break;
                    default: b.Append(e); break;
                }
            }
            throw new FormatException("A string never ends");
        }

        // ---- Writing: dictionaries, lists, strings, numbers, booleans, null and vectors.
        public static string Write(object value) { var b = new StringBuilder(); Put(b, value); return b.ToString(); }
        static void Put(StringBuilder b, object value)
        {
            switch (value)
            {
                case null: b.Append("null"); return;
                case string s: Quote(b, s); return;
                case bool v: b.Append(v ? "true" : "false"); return;
                case float f: Number(b, f); return;
                case double d: Number(b, d); return;
                case int n: b.Append(n.ToString(CultureInfo.InvariantCulture)); return;
                case long l: b.Append(l.ToString(CultureInfo.InvariantCulture)); return;
                case Enum e: Quote(b, e.ToString()); return;
                case Vector3 v:
                    b.Append("{\"x\":"); Number(b, Math.Round(v.x, 2)); b.Append(",\"y\":"); Number(b, Math.Round(v.y, 2));
                    b.Append(",\"z\":"); Number(b, Math.Round(v.z, 2)); b.Append('}');
                    return;
                case IDictionary<string, object> obj:
                {
                    b.Append('{'); bool first = true;
                    foreach (KeyValuePair<string, object> pair in obj)
                    {
                        if (!first) b.Append(','); first = false;
                        Quote(b, pair.Key); b.Append(':'); Put(b, pair.Value);
                    }
                    b.Append('}');
                    return;
                }
                case IEnumerable list:
                {
                    b.Append('['); bool first = true;
                    foreach (object item in list) { if (!first) b.Append(','); first = false; Put(b, item); }
                    b.Append(']');
                    return;
                }
                default: Quote(b, value.ToString()); return;
            }
        }
        static void Number(StringBuilder b, double d)
        {
            if (double.IsNaN(d) || double.IsInfinity(d)) { b.Append("null"); return; }
            b.Append(d.ToString("0.###", CultureInfo.InvariantCulture));
        }
        static void Quote(StringBuilder b, string s)
        {
            b.Append('"');
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': b.Append("\\\""); break;
                    case '\\': b.Append("\\\\"); break;
                    case '\n': b.Append("\\n"); break;
                    case '\r': b.Append("\\r"); break;
                    case '\t': b.Append("\\t"); break;
                    default:
                        if (c < ' ') b.Append("\\u").Append(((int)c).ToString("x4"));
                        else b.Append(c);
                        break;
                }
            }
            b.Append('"');
        }
    }
}
