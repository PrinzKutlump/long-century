#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace LongCentury.Sim;

/// <summary>
/// The canonical JSON text of docs/PARITY.md: JSON.stringify's output, byte for byte. Values are double, string, bool,
/// null, JsObject and List&lt;object?&gt;. Also a JSON reader that builds those values (JSON.parse).
/// </summary>
public static class Canon
{
    /// <summary>Decides whether a key is left out when writing; holder is the object that owns it.</summary>
    public delegate bool Skip(JsObject holder, string key);

    public static string Write(object? value, Skip? skip = null)
    {
        var text = new StringBuilder(1 << 16);
        WriteValue(text, value, skip);
        return text.ToString();
    }

    public static byte[] Utf8(string text) => new UTF8Encoding(false).GetBytes(text);

    /// <summary>SHA-256 of the UTF-8 text, 64 lower-case hex digits (as hashes.txt and stateCoreHash).</summary>
    public static string Sha256(string text) => Convert.ToHexStringLower(SHA256.HashData(Utf8(text)));

    private static void WriteValue(StringBuilder text, object? value, Skip? skip)
    {
        switch (value)
        {
            case null or JsUndefined: text.Append("null"); break;   // undefined in an array is written null
            case bool b: text.Append(b ? "true" : "false"); break;
            case double d: text.Append(double.IsFinite(d) ? Number(d) : "null"); break;
            case string s: WriteString(text, s); break;
            case JsObject o:
                text.Append('{');
                var first = true;
                foreach (var (key, item) in o)
                {
                    if (item is JsUndefined || (skip != null && skip(o, key))) continue;   // JSON.stringify drops undefined
                    if (!first) text.Append(',');
                    first = false;
                    WriteString(text, key);
                    text.Append(':');
                    WriteValue(text, item, skip);
                }
                text.Append('}');
                break;
            case List<object?> list:
                text.Append('[');
                for (var i = 0; i < list.Count; i++)
                {
                    if (i > 0) text.Append(',');
                    WriteValue(text, list[i], skip);
                }
                text.Append(']');
                break;
            default: throw new ArgumentException("Not a JSON value: " + value.GetType().Name);
        }
    }

    /// <summary>
    /// ECMAScript Number::toString for a finite double: the shortest digits that read back to the same double, in plain
    /// notation from 1e-6 up to below 1e21 and exponent notation outside it. -0 is "0".
    /// </summary>
    public static string Number(double value)
    {
        if (value == 0) return "0";
        // .NET Core 3.0+ "R" gives the shortest round-trip digits; only the layout differs from JS.
        var r = value.ToString("R", CultureInfo.InvariantCulture);
        var negative = r[0] == '-';
        if (negative) r = r.Substring(1);
        var exponent = 0;
        var e = r.IndexOf('E');
        if (e >= 0)
        {
            exponent = int.Parse(r.AsSpan(e + 1), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
            r = r.Substring(0, e);
        }
        var dot = r.IndexOf('.');
        var digits = dot < 0 ? r : r.Remove(dot, 1);
        var n = (dot < 0 ? r.Length : dot) + exponent;   // value = 0.digits * 10^n
        var lead = 0;
        while (lead < digits.Length - 1 && digits[lead] == '0') lead++;
        digits = digits.Substring(lead).TrimEnd('0');
        n -= lead;
        var k = digits.Length;
        var s = new StringBuilder(negative ? "-" : "");
        if (k <= n && n <= 21) s.Append(digits).Append('0', n - k);
        else if (0 < n && n <= 21) s.Append(digits, 0, n).Append('.').Append(digits, n, k - n);
        else if (-6 < n && n <= 0) s.Append("0.").Append('0', -n).Append(digits);
        else
        {
            s.Append(digits[0]);
            if (k > 1) s.Append('.').Append(digits, 1, k - 1);
            s.Append('e').Append(n - 1 < 0 ? '-' : '+').Append(Math.Abs(n - 1).ToString(CultureInfo.InvariantCulture));
        }
        return s.ToString();
    }

    /// <summary>JSON.stringify string escaping (well-formed JSON.stringify: lone surrogates as \udXXX).</summary>
    public static void WriteString(StringBuilder text, string s)
    {
        text.Append('"');
        for (var i = 0; i < s.Length; i++)
        {
            var ch = s[i];
            switch (ch)
            {
                case '"': text.Append("\\\""); break;
                case '\\': text.Append("\\\\"); break;
                case '\b': text.Append("\\b"); break;
                case '\f': text.Append("\\f"); break;
                case '\n': text.Append("\\n"); break;
                case '\r': text.Append("\\r"); break;
                case '\t': text.Append("\\t"); break;
                default:
                    if (ch < 0x20) Hex(text, ch);
                    else if (char.IsHighSurrogate(ch) && i + 1 < s.Length && char.IsLowSurrogate(s[i + 1])) text.Append(ch).Append(s[++i]);
                    else if (char.IsSurrogate(ch)) Hex(text, ch);
                    else text.Append(ch);
                    break;
            }
        }
        text.Append('"');
    }

    private static void Hex(StringBuilder text, char ch) => text.Append("\\u").Append(((int)ch).ToString("x4", CultureInfo.InvariantCulture));

    /// <summary>JSON.parse into JsObject / List / double / string / bool / null.</summary>
    public static object? Parse(string json)
    {
        var reader = new Reader(json);
        reader.Space();
        var value = reader.Value();
        reader.Space();
        if (reader.Pos != json.Length) throw reader.Error("text after the JSON value");
        return value;
    }

    private sealed class Reader(string s)
    {
        public int Pos;

        public FormatException Error(string what) => new($"JSON {what} at {Pos}");

        public void Space()
        {
            while (Pos < s.Length && (s[Pos] == ' ' || s[Pos] == '\n' || s[Pos] == '\r' || s[Pos] == '\t')) Pos++;
        }

        public object? Value()
        {
            if (Pos >= s.Length) throw Error("unexpected end");
            switch (s[Pos])
            {
                case '{': return Object();
                case '[': return Array();
                case '"': return String();
                case 't': Word("true"); return true;
                case 'f': Word("false"); return false;
                case 'n': Word("null"); return null;
                default: return Number();
            }
        }

        private void Word(string word)
        {
            if (string.CompareOrdinal(s, Pos, word, 0, word.Length) != 0) throw Error("bad literal");
            Pos += word.Length;
        }

        private JsObject Object()
        {
            var o = new JsObject();
            Pos++;
            Space();
            if (Peek('}')) return o;
            while (true)
            {
                Space();
                if (Pos >= s.Length || s[Pos] != '"') throw Error("expected a key");
                var key = String();
                Space();
                Expect(':');
                Space();
                o.Remove(key);   // JSON.parse: a repeated key keeps the last value
                o[key] = Value();
                Space();
                if (Peek('}')) return o;
                Expect(',');
            }
        }

        private List<object?> Array()
        {
            var list = new List<object?>();
            Pos++;
            Space();
            if (Peek(']')) return list;
            while (true)
            {
                Space();
                list.Add(Value());
                Space();
                if (Peek(']')) return list;
                Expect(',');
            }
        }

        private bool Peek(char ch)
        {
            if (Pos < s.Length && s[Pos] == ch) { Pos++; return true; }
            return false;
        }

        private void Expect(char ch)
        {
            if (!Peek(ch)) throw Error($"expected '{ch}'");
        }

        private string String()
        {
            Pos++;
            var text = new StringBuilder();
            while (true)
            {
                if (Pos >= s.Length) throw Error("unterminated string");
                var ch = s[Pos++];
                if (ch == '"') return text.ToString();
                if (ch != '\\') { text.Append(ch); continue; }
                var esc = s[Pos++];
                switch (esc)
                {
                    case '"': case '\\': case '/': text.Append(esc); break;
                    case 'b': text.Append('\b'); break;
                    case 'f': text.Append('\f'); break;
                    case 'n': text.Append('\n'); break;
                    case 'r': text.Append('\r'); break;
                    case 't': text.Append('\t'); break;
                    case 'u':
                        text.Append((char)int.Parse(s.AsSpan(Pos, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                        Pos += 4;
                        break;
                    default: throw Error("bad escape");
                }
            }
        }

        private double Number()
        {
            var start = Pos;
            while (Pos < s.Length && "+-0123456789.eE".IndexOf(s[Pos]) >= 0) Pos++;
            if (start == Pos) throw Error("unexpected character");
            // double.Parse is correctly rounded since .NET Core 3.0, as JS is.
            return double.Parse(s.AsSpan(start, Pos - start), NumberStyles.Float, CultureInfo.InvariantCulture);
        }
    }
}
