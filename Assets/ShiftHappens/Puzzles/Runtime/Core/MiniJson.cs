// -----------------------------------------------------------------------------
// MiniJson.cs
// A very small JSON reader, so the puzzle code needs no extra Unity package.
//
// Why not JsonUtility?  Unity's built-in JsonUtility cannot read dictionaries
// or values whose type changes ("e": "easel" vs "1": { ... }), and our level
// files use both. Newtonsoft would work too, but this keeps the project free
// of dependencies and the code is easy to read.
//
// The reader turns JSON text into plain C# objects:
//   JSON object  -> Dictionary<string, object>   (keys keep their file order)
//   JSON array   -> List<object>
//   JSON string  -> string
//   JSON number  -> double
//   true/false   -> bool
//   null         -> null
// Errors throw a FormatException that says at which line and column the
// problem is, so a designer can fix a broken level file quickly.
// -----------------------------------------------------------------------------
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ShiftHappens.Puzzles
{
    public static class MiniJson
    {
        /// <summary>Parses a complete JSON document.</summary>
        public static object Parse(string text)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            var reader = new Reader(text);
            reader.SkipWhitespace();
            object value = reader.ReadValue();
            reader.SkipWhitespace();
            if (!reader.AtEnd) reader.Fail("unexpected text after the end of the document");
            return value;
        }

        // The reader walks through the text one character at a time.
        private sealed class Reader
        {
            private readonly string s;
            private int pos;

            public Reader(string text) { s = text; }

            public bool AtEnd => pos >= s.Length;

            public void SkipWhitespace()
            {
                while (pos < s.Length && char.IsWhiteSpace(s[pos])) pos++;
            }

            public object ReadValue()
            {
                if (AtEnd) Fail("unexpected end of file");
                char ch = s[pos];
                switch (ch)
                {
                    case '{': return ReadObject();
                    case '[': return ReadArray();
                    case '"': return ReadString();
                    case 't': Expect("true"); return true;
                    case 'f': Expect("false"); return false;
                    case 'n': Expect("null"); return null;
                    default:
                        if (ch == '-' || char.IsDigit(ch)) return ReadNumber();
                        Fail($"unexpected character '{ch}'");
                        return null; // never reached, Fail always throws
                }
            }

            private Dictionary<string, object> ReadObject()
            {
                var result = new Dictionary<string, object>();
                pos++; // skip '{'
                SkipWhitespace();
                if (Peek() == '}') { pos++; return result; }
                while (true)
                {
                    SkipWhitespace();
                    if (Peek() != '"') Fail("expected a key in double quotes");
                    string key = ReadString();
                    SkipWhitespace();
                    if (Peek() != ':') Fail($"expected ':' after the key \"{key}\"");
                    pos++;
                    SkipWhitespace();
                    if (result.ContainsKey(key)) Fail($"the key \"{key}\" appears twice");
                    result[key] = ReadValue();
                    SkipWhitespace();
                    char c = Peek();
                    if (c == ',') { pos++; continue; }
                    if (c == '}') { pos++; return result; }
                    Fail("expected ',' or '}' (a missing comma is the usual cause)");
                }
            }

            private List<object> ReadArray()
            {
                var result = new List<object>();
                pos++; // skip '['
                SkipWhitespace();
                if (Peek() == ']') { pos++; return result; }
                while (true)
                {
                    SkipWhitespace();
                    result.Add(ReadValue());
                    SkipWhitespace();
                    char c = Peek();
                    if (c == ',') { pos++; continue; }
                    if (c == ']') { pos++; return result; }
                    Fail("expected ',' or ']' (a missing comma is the usual cause)");
                }
            }

            private string ReadString()
            {
                pos++; // skip the opening quote
                var sb = new StringBuilder();
                while (true)
                {
                    if (AtEnd) Fail("a string is not closed with '\"'");
                    char c = s[pos++];
                    if (c == '"') return sb.ToString();
                    if (c != '\\') { sb.Append(c); continue; }
                    if (AtEnd) Fail("unfinished escape sequence");
                    char e = s[pos++];
                    switch (e)
                    {
                        case '"': sb.Append('"'); break;
                        case '\\': sb.Append('\\'); break;
                        case '/': sb.Append('/'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case 'u':
                            if (pos + 4 > s.Length) Fail("unfinished \\u escape");
                            sb.Append((char)Convert.ToInt32(s.Substring(pos, 4), 16));
                            pos += 4;
                            break;
                        default: Fail($"unknown escape '\\{e}'"); break;
                    }
                }
            }

            // Deliberately loose: grab every character that can appear in a number
            // and let double.TryParse decide. Strict JSON number grammar is not
            // worth the code here; a bad number still fails with a clear message.
            // InvariantCulture matters: on a Greek Windows the default culture
            // uses ',' as the decimal mark and "0.5" would not parse.
            private double ReadNumber()
            {
                int start = pos;
                while (pos < s.Length && "+-0123456789.eE".IndexOf(s[pos]) >= 0) pos++;
                string token = s.Substring(start, pos - start);
                if (!double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out double v))
                    Fail($"'{token}' is not a valid number");
                return v;
            }

            private void Expect(string word)
            {
                if (string.CompareOrdinal(s, pos, word, 0, word.Length) != 0) Fail($"expected '{word}'");
                pos += word.Length;
            }

            private char Peek() => AtEnd ? '\0' : s[pos];

            /// <summary>Throws an error that points at the current line and column.</summary>
            public void Fail(string message)
            {
                // Line/column are only worked out here, on the error path, so a
                // normal parse does not pay for counting newlines.
                int line = 1, col = 1;
                for (int i = 0; i < pos && i < s.Length; i++)
                {
                    if (s[i] == '\n') { line++; col = 1; } else col++;
                }
                throw new FormatException($"JSON error at line {line}, column {col}: {message}");
            }
        }
    }
}
