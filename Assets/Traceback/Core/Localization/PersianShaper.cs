using System;
using System.Collections.Generic;
using System.Text;

namespace Traceback.Core
{
    // Joins Arabic-script letters into presentation forms and orders right-to-left text,
    // because the UI text renderer does neither.
    public static class PersianShaper
    {
        private const int Isolated = 0;
        private const int Final = 1;
        private const int Initial = 2;
        private const int Medial = 3;

        private const int NonJoining = 0;
        private const int DualJoining = 1;
        private const int RightJoining = 2;
        private const int Transparent = 3;

        private const char Zwnj = '‌';

        // Letter -> { isolated, final, initial, medial }; 0 = no such form.
        private static readonly Dictionary<char, char[]> Forms = BuildForms();

        public static bool ContainsRtl(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }

            foreach (char c in text)
            {
                if (IsRtlRange(c))
                {
                    return true;
                }
            }

            return false;
        }

        // Full visual order for left-to-right display.
        public static string Shape(string logical)
        {
            return Process(logical, true);
        }

        // Logical order with LTR runs reversed, for a TMP label with isRightToLeftText = true.
        public static string PrepareForRtlText(string logical)
        {
            return Process(logical, false);
        }

        private static string Process(string logical, bool visual)
        {
            if (string.IsNullOrEmpty(logical) || !ContainsRtl(logical))
            {
                return logical;
            }

            string[] lines = logical.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                lines[i] = ProcessLine(lines[i], visual);
            }

            return string.Join("\n", lines);
        }

        private static string ProcessLine(string line, bool visual)
        {
            string shaped = ShapeLetters(line);
            int n = shaped.Length;
            bool[] ltr = MarkLtr(shaped);

            var sb = new StringBuilder(n);
            if (visual)
            {
                // Collect runs, then emit them in reverse order.
                var starts = new List<int>();
                var ends = new List<int>();
                int s = 0;
                while (s < n)
                {
                    int e = s;
                    while (e + 1 < n && ltr[e + 1] == ltr[s])
                    {
                        e++;
                    }

                    starts.Add(s);
                    ends.Add(e);
                    s = e + 1;
                }

                for (int r = starts.Count - 1; r >= 0; r--)
                {
                    if (ltr[starts[r]])
                    {
                        for (int k = starts[r]; k <= ends[r]; k++)
                        {
                            sb.Append(shaped[k]);
                        }
                    }
                    else
                    {
                        for (int k = ends[r]; k >= starts[r]; k--)
                        {
                            sb.Append(Mirror(shaped[k]));
                        }
                    }
                }
            }
            else
            {
                int i = 0;
                while (i < n)
                {
                    if (ltr[i])
                    {
                        int e = i;
                        while (e + 1 < n && ltr[e + 1])
                        {
                            e++;
                        }

                        for (int k = e; k >= i; k--)
                        {
                            sb.Append(shaped[k]);
                        }

                        i = e + 1;
                    }
                    else
                    {
                        sb.Append(Mirror(shaped[i]));
                        i++;
                    }
                }
            }

            return sb.ToString();
        }

        private static string ShapeLetters(string line)
        {
            int n = line.Length;
            var sb = new StringBuilder(n);
            for (int i = 0; i < n; i++)
            {
                char c = line[i];
                if (c == Zwnj)
                {
                    continue;
                }

                int cls = JoinClass(c);
                if (cls == NonJoining || cls == Transparent)
                {
                    sb.Append(c);
                    continue;
                }

                bool connectsPrev = PreviousClass(line, i) == DualJoining;
                int next = NextIndex(line, i);
                char nextChar = next < n ? line[next] : '\0';

                if (c == 'ل' && IsLamAlefSecond(nextChar))
                {
                    sb.Append(LamAlef(nextChar, connectsPrev));
                    // Keep marks that sat between the lam and the alef.
                    for (int k = i + 1; k < next; k++)
                    {
                        sb.Append(line[k]);
                    }

                    i = next;
                    continue;
                }

                bool connectsNext = cls == DualJoining
                    && next < n
                    && (JoinClass(nextChar) == DualJoining || JoinClass(nextChar) == RightJoining);

                int form = connectsPrev ? (connectsNext ? Medial : Final) : (connectsNext ? Initial : Isolated);
                char[] table;
                char mapped = '\0';
                if (Forms.TryGetValue(c, out table))
                {
                    mapped = table[form];
                }

                sb.Append(mapped != '\0' ? mapped : c);
            }

            return sb.ToString();
        }

        private static int PreviousClass(string line, int index)
        {
            for (int k = index - 1; k >= 0; k--)
            {
                int cls = JoinClass(line[k]);
                if (cls != Transparent)
                {
                    return cls;
                }
            }

            return NonJoining;
        }

        private static int NextIndex(string line, int index)
        {
            int k = index + 1;
            while (k < line.Length && JoinClass(line[k]) == Transparent)
            {
                k++;
            }

            return k;
        }

        private static bool IsLamAlefSecond(char c)
        {
            return c == 'ا' || c == 'آ' || c == 'أ' || c == 'إ';
        }

        private static char LamAlef(char alef, bool final)
        {
            switch (alef)
            {
                case 'آ':
                    return final ? 'ﻶ' : 'ﻵ';
                case 'أ':
                    return final ? 'ﻸ' : 'ﻷ';
                case 'إ':
                    return final ? 'ﻺ' : 'ﻹ';
                default:
                    return final ? 'ﻼ' : 'ﻻ';
            }
        }

        private static int JoinClass(char c)
        {
            if ((c >= 'ً' && c <= 'ٟ') || c == 'ٰ')
            {
                return Transparent;
            }

            switch (c)
            {
                case 'ب': case 'پ': case 'ت': case 'ث': case 'ج': case 'چ':
                case 'ح': case 'خ': case 'س': case 'ش': case 'ص': case 'ض':
                case 'ط': case 'ظ': case 'ع': case 'غ': case 'ف': case 'ق':
                case 'ک': case 'ك': case 'گ': case 'ل': case 'م': case 'ن':
                case 'ه': case 'ی': case 'ي': case 'ئ': case 'ـ':
                    return DualJoining;
                case 'ا': case 'آ': case 'أ': case 'إ': case 'ٱ': case 'د':
                case 'ذ': case 'ر': case 'ز': case 'ژ': case 'و': case 'ؤ':
                case 'ة':
                    return RightJoining;
                default:
                    return NonJoining;
            }
        }

        private static bool IsRtlRange(char c)
        {
            return (c >= '؀' && c <= 'ۿ')
                || (c >= 'ݐ' && c <= 'ݿ')
                || (c >= 'ﭐ' && c <= '﷿')
                || (c >= 'ﹰ' && c <= '﻿');
        }

        private static bool IsDigit(char c)
        {
            return (c >= '0' && c <= '9')
                || (c >= '۰' && c <= '۹')
                || (c >= '٠' && c <= '٩');
        }

        private static bool IsStrongLtr(char c)
        {
            return (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || IsDigit(c);
        }

        // true = the char belongs to an LTR run.
        private static bool[] MarkLtr(string s)
        {
            int n = s.Length;
            var ltr = new bool[n];
            for (int i = 0; i < n; i++)
            {
                char c = s[i];
                if (IsStrongLtr(c))
                {
                    ltr[i] = true;
                }
                else if ((c == '+' || c == '-') && i + 1 < n && IsDigit(s[i + 1]))
                {
                    ltr[i] = true;
                }
                else if ((c == '%' || c == '٪') && i > 0 && IsDigit(s[i - 1]))
                {
                    ltr[i] = true;
                }
            }

            // Neutrals between two LTR chars join the run.
            int j = 0;
            while (j < n)
            {
                if (ltr[j] || IsRtlRange(s[j]))
                {
                    j++;
                    continue;
                }

                int e = j;
                while (e + 1 < n && !ltr[e + 1] && !IsRtlRange(s[e + 1]))
                {
                    e++;
                }

                if (j > 0 && e < n - 1 && ltr[j - 1] && ltr[e + 1])
                {
                    for (int k = j; k <= e; k++)
                    {
                        ltr[k] = true;
                    }
                }

                j = e + 1;
            }

            return ltr;
        }

        private static char Mirror(char c)
        {
            switch (c)
            {
                case '(': return ')';
                case ')': return '(';
                case '[': return ']';
                case ']': return '[';
                case '{': return '}';
                case '}': return '{';
                case '<': return '>';
                case '>': return '<';
                case '«': return '»';
                case '»': return '«';
                default: return c;
            }
        }

        private static Dictionary<char, char[]> BuildForms()
        {
            var d = new Dictionary<char, char[]>();
            // Dual-joining: isolated, final, initial, medial.
            Dual(d, 'ئ', 0xFE89);
            Dual(d, 'ب', 0xFE8F);
            Dual(d, 'ت', 0xFE95);
            Dual(d, 'ث', 0xFE99);
            Dual(d, 'ج', 0xFE9D);
            Dual(d, 'ح', 0xFEA1);
            Dual(d, 'خ', 0xFEA5);
            Dual(d, 'س', 0xFEB1);
            Dual(d, 'ش', 0xFEB5);
            Dual(d, 'ص', 0xFEB9);
            Dual(d, 'ض', 0xFEBD);
            Dual(d, 'ط', 0xFEC1);
            Dual(d, 'ظ', 0xFEC5);
            Dual(d, 'ع', 0xFEC9);
            Dual(d, 'غ', 0xFECD);
            Dual(d, 'ف', 0xFED1);
            Dual(d, 'ق', 0xFED5);
            Dual(d, 'ك', 0xFED9);
            Dual(d, 'ل', 0xFEDD);
            Dual(d, 'م', 0xFEE1);
            Dual(d, 'ن', 0xFEE5);
            Dual(d, 'ه', 0xFEE9);
            Dual(d, 'ي', 0xFEF1);
            Dual(d, 'پ', 0xFB56);
            Dual(d, 'چ', 0xFB7A);
            Dual(d, 'ک', 0xFB8E);
            Dual(d, 'گ', 0xFB92);
            Dual(d, 'ی', 0xFBFC);
            // Right-joining: isolated, final.
            Right(d, 'آ', 0xFE81);
            Right(d, 'أ', 0xFE83);
            Right(d, 'ؤ', 0xFE85);
            Right(d, 'إ', 0xFE87);
            Right(d, 'ا', 0xFE8D);
            Right(d, 'ة', 0xFE93);
            Right(d, 'د', 0xFEA9);
            Right(d, 'ذ', 0xFEAB);
            Right(d, 'ر', 0xFEAD);
            Right(d, 'ز', 0xFEAF);
            Right(d, 'و', 0xFEED);
            Right(d, 'ژ', 0xFB8A);
            return d;
        }

        private static void Dual(Dictionary<char, char[]> d, char letter, int isolated)
        {
            d[letter] = new[] { (char)isolated, (char)(isolated + 1), (char)(isolated + 2), (char)(isolated + 3) };
        }

        private static void Right(Dictionary<char, char[]> d, char letter, int isolated)
        {
            d[letter] = new[] { (char)isolated, (char)(isolated + 1), '\0', '\0' };
        }
    }
}
