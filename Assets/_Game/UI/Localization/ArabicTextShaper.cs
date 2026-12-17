using System;
using System.Collections.Generic;
using System.Text;

namespace Game.UI.Localization
{
    /// <summary>
    /// Full Arabic Contextual Shaper + BiDi RTL visual-order formatter for Unity UI / TMP.
    /// Converts logical UTF-8 Arabic (mixed with numbers, punctuation, or Latin proper names)
    /// into connected Arabic Presentation Forms-B with Lam-Alef ligatures and proper RTL line order.
    /// </summary>
    public static class ArabicTextShaper
    {
        private readonly struct GlyphForms
        {
            public readonly char Isolated;
            public readonly char Final;
            public readonly char Initial;
            public readonly char Medial;
            public readonly bool CanConnectAfter;

            public GlyphForms(char iso, char fin, char ini, char med, bool canAfter)
            {
                Isolated = iso;
                Final = fin;
                Initial = ini;
                Medial = med;
                CanConnectAfter = canAfter;
            }
        }

        private static readonly Dictionary<char, GlyphForms> Letters = new Dictionary<char, GlyphForms>
        {
            ['\u0621'] = new GlyphForms('\uFE80', '\uFE80', '\uFE80', '\uFE80', false), // Hamza
            ['\u0622'] = new GlyphForms('\uFE81', '\uFE82', '\uFE81', '\uFE82', false), // Alef Madda
            ['\u0623'] = new GlyphForms('\uFE83', '\uFE84', '\uFE83', '\uFE84', false), // Alef Hamza Above
            ['\u0624'] = new GlyphForms('\uFE85', '\uFE86', '\uFE85', '\uFE86', false), // Waw Hamza
            ['\u0625'] = new GlyphForms('\uFE87', '\uFE88', '\uFE87', '\uFE88', false), // Alef Hamza Below
            ['\u0626'] = new GlyphForms('\uFE89', '\uFE8A', '\uFE8B', '\uFE8C', true),  // Yeh Hamza
            ['\u0627'] = new GlyphForms('\uFE8D', '\uFE8E', '\uFE8D', '\uFE8E', false), // Alef
            ['\u0628'] = new GlyphForms('\uFE8F', '\uFE90', '\uFE91', '\uFE92', true),  // Beh
            ['\u0629'] = new GlyphForms('\uFE93', '\uFE94', '\uFE93', '\uFE94', false), // Teh Marbuta
            ['\u062A'] = new GlyphForms('\uFE95', '\uFE96', '\uFE97', '\uFE98', true),  // Teh
            ['\u062B'] = new GlyphForms('\uFE99', '\uFE9A', '\uFE9B', '\uFE9C', true),  // Theh
            ['\u062C'] = new GlyphForms('\uFE9D', '\uFE9E', '\uFE9F', '\uFEA0', true),  // Jeem
            ['\u062D'] = new GlyphForms('\uFEA1', '\uFEA2', '\uFEA3', '\uFEA4', true),  // Hah
            ['\u062E'] = new GlyphForms('\uFEA5', '\uFEA6', '\uFEA7', '\uFEA8', true),  // Khah
            ['\u062F'] = new GlyphForms('\uFEA9', '\uFEAA', '\uFEA9', '\uFEAA', false), // Dal
            ['\u0630'] = new GlyphForms('\uFEAB', '\uFEAC', '\uFEAB', '\uFEAC', false), // Thal
            ['\u0631'] = new GlyphForms('\uFEAD', '\uFEAE', '\uFEAD', '\uFEAE', false), // Reh
            ['\u0632'] = new GlyphForms('\uFEAF', '\uFEB0', '\uFEAF', '\uFEB0', false), // Zain
            ['\u0633'] = new GlyphForms('\uFEB1', '\uFEB2', '\uFEB3', '\uFEB4', true),  // Seen
            ['\u0634'] = new GlyphForms('\uFEB5', '\uFEB6', '\uFEB7', '\uFEB8', true),  // Sheen
            ['\u0635'] = new GlyphForms('\uFEB9', '\uFEBA', '\uFEBB', '\uFEBC', true),  // Sad
            ['\u0636'] = new GlyphForms('\uFEBD', '\uFEBE', '\uFEBF', '\uFEC0', true),  // Dad
            ['\u0637'] = new GlyphForms('\uFEC1', '\uFEC2', '\uFEC3', '\uFEC4', true),  // Tah
            ['\u0638'] = new GlyphForms('\uFEC5', '\uFEC6', '\uFEC7', '\uFEC8', true),  // Zah
            ['\u0639'] = new GlyphForms('\uFEC9', '\uFECA', '\uFECB', '\uFECC', true),  // Ain
            ['\u063A'] = new GlyphForms('\uFECD', '\uFECE', '\uFECF', '\uFED0', true),  // Ghain
            ['\u0640'] = new GlyphForms('\u0640', '\u0640', '\u0640', '\u0640', true),  // Tatweel
            ['\u0641'] = new GlyphForms('\uFED1', '\uFED2', '\uFED3', '\uFED4', true),  // Feh
            ['\u0642'] = new GlyphForms('\uFED5', '\uFED6', '\uFED7', '\uFED8', true),  // Qaf
            ['\u0643'] = new GlyphForms('\uFED9', '\uFEDA', '\uFEDB', '\uFEDC', true),  // Kaf
            ['\u0644'] = new GlyphForms('\uFEDD', '\uFEDE', '\uFEDF', '\uFEE0', true),  // Lam
            ['\u0645'] = new GlyphForms('\uFEE1', '\uFEE2', '\uFEE3', '\uFEE4', true),  // Meem
            ['\u0646'] = new GlyphForms('\uFEE5', '\uFEE6', '\uFEE7', '\uFEE8', true),  // Noon
            ['\u0647'] = new GlyphForms('\uFEE9', '\uFEEA', '\uFEEB', '\uFEEC', true),  // Heh
            ['\u0648'] = new GlyphForms('\uFEED', '\uFEEE', '\uFEED', '\uFEEE', false), // Waw
            ['\u0649'] = new GlyphForms('\uFEEF', '\uFEF0', '\uFEEF', '\uFEF0', false), // Alef Maksura
            ['\u064A'] = new GlyphForms('\uFEF1', '\uFEF2', '\uFEF3', '\uFEF4', true),  // Yeh
            ['\u067E'] = new GlyphForms('\uFB56', '\uFB57', '\uFB58', '\uFB59', true),  // Peh
            ['\u0686'] = new GlyphForms('\uFB7A', '\uFB7B', '\uFB7C', '\uFB7D', true),  // Tcheh
            ['\u06A9'] = new GlyphForms('\uFB8E', '\uFB8F', '\uFB90', '\uFB91', true),  // Keheh
            ['\u06CC'] = new GlyphForms('\uFBFC', '\uFBFD', '\uFBFE', '\uFBFF', true),  // Farsi Yeh
        };

        public static bool ContainsArabic(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if ((c >= '\u0600' && c <= '\u06FF') || (c >= '\uFE70' && c <= '\uFEFF'))
                    return true;
            }
            return false;
        }

        private static bool ContainsPresentationForms(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c >= '\uFE70' && c <= '\uFEFF')
                    return true;
            }
            return false;
        }

        private static bool IsArabicLetter(char c) => Letters.ContainsKey(c);

        private static bool IsDiacritic(char c)
        {
            return (c >= '\u064B' && c <= '\u065F') || c == '\u0670';
        }

        private static bool IsRtlChar(char c)
        {
            return (c >= '\u0600' && c <= '\u065F') ||
                   (c >= '\u066E' && c <= '\u06FF') ||
                   (c >= '\uFE70' && c <= '\uFEFF');
        }

        private static bool IsLtrTokenChar(char c)
        {
            if (c >= '0' && c <= '9') return true;
            if ((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z')) return true;
            if (c >= '\u0660' && c <= '\u0669') return true; // Arabic-Indic numerals stay LTR internally
            return false;
        }

        /// <summary>
        /// Shapes logical Arabic text and reorders visual runs for LTR UI renderers (Unity UI Text / TMP).
        /// If maxCharsPerLine > 0, performs logical word wrapping BEFORE visual reversal so wrapped lines
        /// read strictly top-to-bottom and right-to-left.
        /// </summary>
        public static string Shape(string text, int maxCharsPerLine = 0)
        {
            if (string.IsNullOrEmpty(text) || !ContainsArabic(text) || ContainsPresentationForms(text))
                return text ?? string.Empty;

            var paragraphs = text.Replace("\r\n", "\n").Split('\n');
            var outLines = new List<string>(paragraphs.Length * 2);

            for (int p = 0; p < paragraphs.Length; p++)
            {
                string para = paragraphs[p];
                if (string.IsNullOrEmpty(para))
                {
                    outLines.Add(string.Empty);
                    continue;
                }

                int effectiveWrap = maxCharsPerLine > 8 ? maxCharsPerLine : (para.Length > 42 ? 42 : 0);
                if (effectiveWrap > 8 && para.Length > effectiveWrap)
                {
                    var wrapped = WrapLogicalLines(para, effectiveWrap);
                    for (int w = 0; w < wrapped.Count; w++)
                        outLines.Add(ShapeSingleLine(wrapped[w]));
                }
                else
                {
                    outLines.Add(ShapeSingleLine(para));
                }
            }

            return string.Join("\n", outLines);
        }

        private static List<string> WrapLogicalLines(string line, int maxChars)
        {
            var result = new List<string>();
            var words = line.Split(' ');
            var current = new StringBuilder();
            for (int i = 0; i < words.Length; i++)
            {
                string w = words[i];
                if (current.Length == 0)
                {
                    current.Append(w);
                }
                else if (current.Length + 1 + w.Length <= maxChars)
                {
                    current.Append(' ').Append(w);
                }
                else
                {
                    result.Add(current.ToString());
                    current.Clear();
                    current.Append(w);
                }
            }
            if (current.Length > 0) result.Add(current.ToString());
            return result;
        }

        private static string ShapeSingleLine(string logical)
        {
            if (string.IsNullOrEmpty(logical)) return string.Empty;

            // Step 1: Contextual Arabic Shaping & Lam-Alef Ligatures in logical order
            string shapedLogical = ApplyContextualForms(logical);

            // Step 2: BiDi Reordering for RTL base paragraph
            // Split into visual runs: RTL runs (reversed char-by-char), LTR runs (numbers/Latin kept forward),
            // neutral punctuation/spaces resolved to context.
            return ReorderBidiRtl(shapedLogical);
        }

        private static string ApplyContextualForms(string input)
        {
            int n = input.Length;
            var sb = new StringBuilder(n);

            // Strip or skip diacritics for neighbor lookup while preserving clean base characters
            for (int i = 0; i < n; i++)
            {
                char c = input[i];
                if (IsDiacritic(c)) continue;

                // Handle Lam-Alef ligatures
                if (c == '\u0644')
                {
                    int nextIdx = NextBaseCharIndex(input, i + 1);
                    if (nextIdx >= 0)
                    {
                        char nextCh = input[nextIdx];
                        if (nextCh == '\u0627' || nextCh == '\u0622' || nextCh == '\u0623' || nextCh == '\u0625')
                        {
                            bool prevConnects = PrevConnectsAfter(input, i - 1);
                            char lig = nextCh switch
                            {
                                '\u0622' => prevConnects ? '\uFEF6' : '\uFEF5', // Lam-Alef Madda
                                '\u0623' => prevConnects ? '\uFEF8' : '\uFEF7', // Lam-Alef Hamza Above
                                '\u0625' => prevConnects ? '\uFEFA' : '\uFEF9', // Lam-Alef Hamza Below
                                _        => prevConnects ? '\uFEFC' : '\uFEFB', // Lam-Alef
                            };
                            sb.Append(lig);
                            i = nextIdx;
                            continue;
                        }
                    }
                }

                if (Letters.TryGetValue(c, out var forms))
                {
                    bool prevConnects = PrevConnectsAfter(input, i - 1);
                    bool nextConnects = NextIsArabicLetter(input, i + 1) && forms.CanConnectAfter;

                    if (prevConnects && nextConnects) sb.Append(forms.Medial);
                    else if (prevConnects) sb.Append(forms.Final);
                    else if (nextConnects) sb.Append(forms.Initial);
                    else sb.Append(forms.Isolated);
                }
                else
                {
                    sb.Append(c);
                }
            }

            return sb.ToString();
        }

        private static int NextBaseCharIndex(string s, int start)
        {
            for (int i = start; i < s.Length; i++)
                if (!IsDiacritic(s[i])) return i;
            return -1;
        }

        private static bool PrevConnectsAfter(string s, int start)
        {
            for (int i = start; i >= 0; i--)
            {
                if (IsDiacritic(s[i])) continue;
                return Letters.TryGetValue(s[i], out var f) && f.CanConnectAfter;
            }
            return false;
        }

        private static bool NextIsArabicLetter(string s, int start)
        {
            int idx = NextBaseCharIndex(s, start);
            return idx >= 0 && IsArabicLetter(s[idx]);
        }

        private static string ReorderBidiRtl(string s)
        {
            // Tokenize into LTR tokens (Latin words, numbers with internal . , : / + - %) vs individual RTL/neutral chars
            var tokens = new List<string>(s.Length);
            int i = 0;
            while (i < s.Length)
            {
                char c = s[i];
                if (IsLtrTokenChar(c) || ((c == '+' || c == '-') && i + 1 < s.Length && IsLtrTokenChar(s[i + 1])))
                {
                    int start = i;
                    i++;
                    while (i < s.Length)
                    {
                        char nc = s[i];
                        if (IsLtrTokenChar(nc)) { i++; continue; }
                        if ((nc == '.' || nc == ',' || nc == ':' || nc == '/' || nc == '-' || nc == ' ') &&
                            i + 1 < s.Length && IsLtrTokenChar(s[i + 1]))
                        {
                            // Keep numeric punctuation or two Latin words together as one LTR phrase
                            if (nc == ' ' && (s[start] < 'A' && !(i + 1 < s.Length && s[i + 1] >= 'A'))) break;
                            i++;
                            continue;
                        }
                        if (nc == '%' || nc == '\u066A') { i++; continue; }
                        break;
                    }
                    tokens.Add(s.Substring(start, i - start));
                }
                else if ((c == '>' || c == '<') && i + 1 < s.Length && s[i + 1] == '=')
                {
                    // Mirror two-character comparison operators as an atomic token so ">=" renders "<=" in RTL
                    tokens.Add(c == '>' ? "<=" : ">=");
                    i += 2;
                }
                else
                {
                    tokens.Add(MirrorBracket(c).ToString());
                    i++;
                }
            }

            // Reverse token order to produce visual left-to-right output for RTL reading
            var result = new StringBuilder(s.Length);
            for (int t = tokens.Count - 1; t >= 0; t--)
            {
                result.Append(tokens[t]);
            }
            return result.ToString();
        }

        private static char MirrorBracket(char c)
        {
            return c switch
            {
                '(' => ')',
                ')' => '(',
                '[' => ']',
                ']' => '[',
                '{' => '}',
                '}' => '{',
                '<' => '>',
                '>' => '<',
                '\u00AB' => '\u00BB', // « -> »
                '\u00BB' => '\u00AB', // » -> «
                _ => c
            };
        }
    }
}
