using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace VikingCoach.Core.Ai
{
    /// <summary>
    /// JSON tối giản, để không phải kèm thư viện dễ xung đột với mod khác.
    /// Object là Dictionary(string, object), mảng là List(object), số là double.
    /// </summary>
    public static class MiniJson
    {
        public static object Parse(string s)
        {
            var i = 0;
            var v = Value(s, ref i, 0);
            Skip(s, ref i);
            if (i != s.Length) throw new FormatException("JSON thừa ký tự ở " + i);
            return v;
        }

        public static Dictionary<string, object> Obj(object v) => v as Dictionary<string, object>;
        public static object Get(object v, string key) => v is Dictionary<string, object> d && d.TryGetValue(key, out var x) ? x : null;
        public static string Str(object v, string key) => Get(v, key) as string ?? "";
        public static List<object> List(object v, string key) => Get(v, key) as List<object> ?? new List<object>();

        /// <summary>Danh sách chuỗi; nhận cả một chuỗi đơn vì model nhỏ hay truyền sai kiểu.</summary>
        public static List<string> Strings(object v, string key)
        {
            if (Get(v, key) is string one) return one.Split(',').Select(x => x.Trim()).Where(x => x.Length > 0).ToList();
            return List(v, key).OfType<string>().ToList();
        }

        static void Skip(string s, ref int i) { while (i < s.Length && (s[i] == ' ' || s[i] == '\n' || s[i] == '\r' || s[i] == '\t')) i++; }

        static object Value(string s, ref int i, int depth)
        {
            if (depth > 64) throw new FormatException("JSON lồng quá sâu");
            Skip(s, ref i);
            if (i >= s.Length) throw new FormatException("JSON bị cụt");
            var c = s[i];
            if (c == '{')
            {
                var d = new Dictionary<string, object>();
                for (i++; ;)
                {
                    Skip(s, ref i);
                    if (Peek(s, i) == '}') { i++; return d; }
                    if (d.Count > 0) { Expect(s, ref i, ','); Skip(s, ref i); }
                    var key = Text(s, ref i);
                    Skip(s, ref i);
                    Expect(s, ref i, ':');
                    d[key] = Value(s, ref i, depth + 1);
                }
            }
            if (c == '[')
            {
                var l = new List<object>();
                for (i++; ;)
                {
                    Skip(s, ref i);
                    if (Peek(s, i) == ']') { i++; return l; }
                    if (l.Count > 0) Expect(s, ref i, ',');
                    l.Add(Value(s, ref i, depth + 1));
                }
            }
            if (c == '"') return Text(s, ref i);
            foreach (var (word, value) in new (string, object)[] { ("true", true), ("false", false), ("null", null) })
                if (string.CompareOrdinal(s, i, word, 0, word.Length) == 0) { i += word.Length; return value; }
            var from = i;
            while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
            if (!double.TryParse(s.Substring(from, i - from), NumberStyles.Float, CultureInfo.InvariantCulture, out var n)) throw new FormatException("JSON sai ở " + from);
            return n;
        }

        static char Peek(string s, int i) => i < s.Length ? s[i] : throw new FormatException("JSON bị cụt");
        static void Expect(string s, ref int i, char c) { if (Peek(s, i) != c) throw new FormatException("JSON cần '" + c + "' ở " + i); i++; }

        static string Text(string s, ref int i)
        {
            Expect(s, ref i, '"');
            var b = new StringBuilder();
            while (Peek(s, i) != '"')
            {
                var c = s[i++];
                if (c != '\\') { b.Append(c); continue; }
                c = Peek(s, i); i++;
                if (c == 'u')
                {
                    if (i + 4 > s.Length) throw new FormatException("JSON bị cụt");
                    b.Append((char)int.Parse(s.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                    i += 4;
                }
                else b.Append(c == 'n' ? '\n' : c == 't' ? '\t' : c == 'r' ? '\r' : c == 'b' ? '\b' : c == 'f' ? '\f' : c);
            }
            i++;
            return b.ToString();
        }

        public static string Write(object v)
        {
            switch (v)
            {
                case null: return "null";
                case string s: return Json.Str(s);
                case bool b: return b ? "true" : "false";
                case IDictionary<string, object> d: return "{" + string.Join(",", d.Select(k => Json.Str(k.Key) + ":" + Write(k.Value))) + "}";
                case System.Collections.IEnumerable e: return "[" + string.Join(",", e.Cast<object>().Select(Write)) + "]";
                case IFormattable f: return f.ToString(null, CultureInfo.InvariantCulture);
                default: return Json.Str(v.ToString());
            }
        }
    }
}
