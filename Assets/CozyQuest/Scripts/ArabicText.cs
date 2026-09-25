using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace CozyQuest
{
    /// <summary>Arabic for Unity's UI Text, which draws letters one by one, left to right. Each letter is swapped for
    /// the form it takes beside its neighbours (Unicode presentation forms, which the Arabic font carries), lam and alef
    /// become one, and each line is laid out right to left with numbers, key names and Latin words kept in their own
    /// order. Lines are broken to the label's width here, because breaking them after reversing would put the end of a
    /// sentence on the first line. Rich-text tags survive the reversal.</summary>
    public static class ArabicText
    {
        // isolated, final, initial, medial; two forms for letters that never join the letter after them.
        static readonly Dictionary<char, char[]> Forms = new Dictionary<char, char[]>
        {
            {'ء', new[]{'ﺀ'}}, {'آ', new[]{'ﺁ','ﺂ'}}, {'أ', new[]{'ﺃ','ﺄ'}}, {'ؤ', new[]{'ﺅ','ﺆ'}},
            {'إ', new[]{'ﺇ','ﺈ'}}, {'ئ', new[]{'ﺉ','ﺊ','ﺋ','ﺌ'}}, {'ا', new[]{'ﺍ','ﺎ'}},
            {'ب', new[]{'ﺏ','ﺐ','ﺑ','ﺒ'}}, {'ة', new[]{'ﺓ','ﺔ'}}, {'ت', new[]{'ﺕ','ﺖ','ﺗ','ﺘ'}},
            {'ث', new[]{'ﺙ','ﺚ','ﺛ','ﺜ'}}, {'ج', new[]{'ﺝ','ﺞ','ﺟ','ﺠ'}}, {'ح', new[]{'ﺡ','ﺢ','ﺣ','ﺤ'}},
            {'خ', new[]{'ﺥ','ﺦ','ﺧ','ﺨ'}}, {'د', new[]{'ﺩ','ﺪ'}}, {'ذ', new[]{'ﺫ','ﺬ'}}, {'ر', new[]{'ﺭ','ﺮ'}},
            {'ز', new[]{'ﺯ','ﺰ'}}, {'س', new[]{'ﺱ','ﺲ','ﺳ','ﺴ'}}, {'ش', new[]{'ﺵ','ﺶ','ﺷ','ﺸ'}},
            {'ص', new[]{'ﺹ','ﺺ','ﺻ','ﺼ'}}, {'ض', new[]{'ﺽ','ﺾ','ﺿ','ﻀ'}}, {'ط', new[]{'ﻁ','ﻂ','ﻃ','ﻄ'}},
            {'ظ', new[]{'ﻅ','ﻆ','ﻇ','ﻈ'}}, {'ع', new[]{'ﻉ','ﻊ','ﻋ','ﻌ'}}, {'غ', new[]{'ﻍ','ﻎ','ﻏ','ﻐ'}},
            {'ف', new[]{'ﻑ','ﻒ','ﻓ','ﻔ'}}, {'ق', new[]{'ﻕ','ﻖ','ﻗ','ﻘ'}}, {'ك', new[]{'ﻙ','ﻚ','ﻛ','ﻜ'}},
            {'ل', new[]{'ﻝ','ﻞ','ﻟ','ﻠ'}}, {'م', new[]{'ﻡ','ﻢ','ﻣ','ﻤ'}}, {'ن', new[]{'ﻥ','ﻦ','ﻧ','ﻨ'}},
            {'ه', new[]{'ﻩ','ﻪ','ﻫ','ﻬ'}}, {'و', new[]{'ﻭ','ﻮ'}}, {'ى', new[]{'ﻯ','ﻰ'}},
            {'ي', new[]{'ﻱ','ﻲ','ﻳ','ﻴ'}},
        };
        // Lam followed by an alef: isolated and final ligatures.
        static readonly Dictionary<char, char[]> LamAlef = new Dictionary<char, char[]>
        {
            {'آ', new[]{'ﻵ','ﻶ'}}, {'أ', new[]{'ﻷ','ﻸ'}}, {'إ', new[]{'ﻹ','ﻺ'}}, {'ا', new[]{'ﻻ','ﻼ'}},
        };
        const char Tatweel = 'ـ', Lam = 'ل';
        static bool Transparent(char c) => c >= 'ً' && c <= 'ٟ' || c == 'ٰ';
        static bool Letter(char c) => Forms.ContainsKey(c) || c == Tatweel;
        static bool JoinsForward(char c) => c == Tatweel || Forms.TryGetValue(c, out char[] f) && f.Length == 4;
        public static bool IsArabic(char c) => c >= '؀' && c <= 'ۿ' || c >= 'ﭐ' && c <= '﷿' || c >= 'ﹰ' && c <= '﻿';

        /// <summary>Joins the letters of logical-order Arabic text into their contextual forms. The order is unchanged.</summary>
        public static string Shape(string text)
        {
            var output = new StringBuilder(text.Length);
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (!Forms.ContainsKey(c)) { output.Append(c); continue; }
                int p = i - 1; while (p >= 0 && Transparent(text[p])) p--;
                int n = i + 1; while (n < text.Length && Transparent(text[n])) n++;
                bool fromPrevious = p >= 0 && JoinsForward(text[p]);
                if (c == Lam && n < text.Length && LamAlef.TryGetValue(text[n], out char[] ligature))
                {
                    output.Append(ligature[fromPrevious ? 1 : 0]);
                    for (int k = i + 1; k < n; k++) output.Append(text[k]);
                    i = n;
                    continue;
                }
                char[] forms = Forms[c];
                bool toNext = forms.Length == 4 && n < text.Length && Letter(text[n]);
                int form = fromPrevious ? (toNext ? 3 : 1) : (toNext ? 2 : 0);
                if (form >= forms.Length) form = fromPrevious ? 1 : 0;
                output.Append(forms[Mathf.Min(form, forms.Length - 1)]);
            }
            return output.ToString();
        }

        // A rich-text tag, or one character and the marks that sit on it.
        struct Token { public string text; public bool tag, closing, ltr; public int partner; }
        static List<Token> Tokens(string line)
        {
            var tokens = new List<Token>();
            var open = new Stack<int>();
            for (int i = 0; i < line.Length; i++)
            {
                if (line[i] == '<')
                {
                    int end = line.IndexOf('>', i);
                    if (end > i && (end - i) < 40)
                    {
                        string tag = line.Substring(i, end - i + 1);
                        var token = new Token { text = tag, tag = true, closing = tag.StartsWith("</"), partner = -1 };
                        if (token.closing && open.Count > 0) { int o = open.Pop(); token.partner = o; var opening = tokens[o]; opening.partner = tokens.Count; tokens[o] = opening; }
                        else if (!token.closing) open.Push(tokens.Count);
                        tokens.Add(token);
                        i = end;
                        continue;
                    }
                }
                int start = i;
                while (i + 1 < line.Length && Transparent(line[i + 1])) i++;
                char c = line[start];
                bool strongLtr = char.IsLetterOrDigit(c) && !IsArabic(c);
                tokens.Add(new Token { text = line.Substring(start, i - start + 1), ltr = strongLtr, partner = -1 });
            }
            return tokens;
        }
        static string Mirror(string s) => s == "(" ? ")" : s == ")" ? "(" : s == "[" ? "]" : s == "]" ? "[" : s == "«" ? "»" : s == "»" ? "«" : s;
        /// <summary>One line of logical-order text as it should be drawn, left to right.</summary>
        public static string Visual(string line)
        {
            var tokens = Tokens(Shape(line));
            // Runs of left-to-right text (Latin, digits, and what lies between them) keep their order; the rest reverses.
            var runs = new List<(int start, int end, bool ltr)>();
            int k = 0;
            while (k < tokens.Count)
            {
                if (tokens[k].ltr)
                {
                    int end = k;
                    for (int j = k + 1; j < tokens.Count; j++)
                    {
                        if (tokens[j].tag) continue;
                        if (tokens[j].ltr) { end = j; continue; }
                        char c = tokens[j].text[0];
                        if (IsArabic(c) || c == '\n') break;
                    }
                    runs.Add((k, end, true)); k = end + 1;
                }
                else
                {
                    int end = k;
                    while (end + 1 < tokens.Count && !tokens[end + 1].ltr) end++;
                    runs.Add((k, end, false)); k = end + 1;
                }
            }
            var output = new StringBuilder(line.Length + 8);
            string Tag(int index)
            {
                Token t = tokens[index];
                // Reversed, a closing tag now comes first: it opens, with the opening tag's settings, and the opening closes.
                if (t.closing) return t.partner >= 0 ? tokens[t.partner].text : "";
                if (t.partner < 0) return "";
                string name = t.text.Substring(1, t.text.Length - 2).Split('=', ' ')[0];
                return "</" + name + ">";
            }
            for (int r = runs.Count - 1; r >= 0; r--)
            {
                var (start, end, ltr) = runs[r];
                if (ltr)
                {
                    // Tags inside a run that keeps its order stay as they are.
                    for (int i = start; i <= end; i++) output.Append(tokens[i].text);
                }
                else for (int i = end; i >= start; i--) output.Append(tokens[i].tag ? Tag(i) : Mirror(tokens[i].text));
            }
            return output.ToString();
        }
        static readonly Dictionary<Text, TextAnchor> leftAligned = new Dictionary<Text, TextAnchor>();
        /// <summary>Lays text out right to left on a label: broken into lines that fit its width (in logical order),
        /// each line turned to visual order, and the label aligned to the right.</summary>
        public static string Layout(Text label, string text)
        {
            Align(label, true);
            float width = label.rectTransform.rect.width;
            bool wrap = label.horizontalOverflow == HorizontalWrapMode.Wrap && width > 1f;
            var lines = new List<string>();
            foreach (string paragraph in text.Split('\n'))
            {
                if (!wrap) { lines.Add(Visual(paragraph)); continue; }
                string[] words = paragraph.Split(' ');
                string current = "";
                foreach (string word in words)
                {
                    string candidate = current.Length == 0 ? word : current + " " + word;
                    if (current.Length > 0 && Width(label, Visual(candidate)) > width) { lines.Add(Visual(current)); current = word; }
                    else current = candidate;
                }
                lines.Add(Visual(current));
            }
            return string.Join("\n", lines);
        }
        static float Width(Text label, string visual)
        {
            var settings = label.GetGenerationSettings(new Vector2(float.MaxValue, float.MaxValue));
            settings.horizontalOverflow = HorizontalWrapMode.Overflow;
            return label.cachedTextGeneratorForLayout.GetPreferredWidth(visual, settings) / label.pixelsPerUnit;
        }
        /// <summary>Right to left, a label that reads from the left is turned to read from the right; back again after.</summary>
        public static void Align(Text label, bool rightToLeft)
        {
            if (!label) return;
            if (rightToLeft)
            {
                TextAnchor a = label.alignment;
                TextAnchor flipped = a switch
                {
                    TextAnchor.UpperLeft => TextAnchor.UpperRight, TextAnchor.MiddleLeft => TextAnchor.MiddleRight, TextAnchor.LowerLeft => TextAnchor.LowerRight,
                    TextAnchor.UpperRight => TextAnchor.UpperLeft, TextAnchor.MiddleRight => TextAnchor.MiddleLeft, TextAnchor.LowerRight => TextAnchor.LowerLeft,
                    _ => a,
                };
                if (flipped != a && !leftAligned.ContainsKey(label)) { leftAligned[label] = a; label.alignment = flipped; }
            }
            else if (leftAligned.TryGetValue(label, out TextAnchor original)) { label.alignment = original; leftAligned.Remove(label); }
        }
        /// <summary>Puts every label that was turned for right-to-left back as it was.</summary>
        public static void RestoreAll()
        {
            foreach (var pair in leftAligned) if (pair.Key) pair.Key.alignment = pair.Value;
            leftAligned.Clear();
        }
    }
}
