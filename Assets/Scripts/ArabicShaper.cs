using System;
using System.Collections.Generic;
using System.Text;

/// <summary>
/// Lightweight Arabic contextual shaper + RTL BiDi visual order converter for Unity UI.Text.
/// Ensures connected Arabic glyphs and proper Right-to-Left ordering on Android & Desktop.
/// </summary>
public static class ArabicShaper
{
    private struct Form
    {
        public char Isolated;
        public char Final;
        public char Initial;
        public char Medial;

        public Form(char iso, char fin, char ini, char med)
        {
            Isolated = iso;
            Final = fin;
            Initial = ini;
            Medial = med;
        }
    }

    private static readonly Dictionary<char, Form> Forms = new Dictionary<char, Form>
    {
        { '\u0621', new Form('\uFE80', '\uFE80', '\uFE80', '\uFE80') }, // Hamza
        { '\u0622', new Form('\uFE81', '\uFE82', '\uFE81', '\uFE82') }, // Alef Madda
        { '\u0623', new Form('\uFE83', '\uFE84', '\uFE83', '\uFE84') }, // Alef Hamza Above
        { '\u0624', new Form('\uFE85', '\uFE86', '\uFE85', '\uFE86') }, // Waw Hamza
        { '\u0625', new Form('\uFE87', '\uFE88', '\uFE87', '\uFE88') }, // Alef Hamza Below
        { '\u0626', new Form('\uFE89', '\uFE8A', '\uFE8B', '\uFE8C') }, // Yeh Hamza
        { '\u0627', new Form('\uFE8D', '\uFE8E', '\uFE8D', '\uFE8E') }, // Alef
        { '\u0628', new Form('\uFE8F', '\uFE90', '\uFE91', '\uFE92') }, // Beh
        { '\u0629', new Form('\uFE93', '\uFE94', '\uFE93', '\uFE94') }, // Teh Marbuta
        { '\u062A', new Form('\uFE95', '\uFE96', '\uFE97', '\uFE98') }, // Teh
        { '\u062B', new Form('\uFE99', '\uFE9A', '\uFE9B', '\uFE9C') }, // Theh
        { '\u062C', new Form('\uFE9D', '\uFE9E', '\uFE9F', '\uFEA0') }, // Jeem
        { '\u062D', new Form('\uFEA1', '\uFEA2', '\uFEA3', '\uFEA4') }, // Hah
        { '\u062E', new Form('\uFEA5', '\uFEA6', '\uFEA7', '\uFEA8') }, // Khah
        { '\u062F', new Form('\uFEA9', '\uFEAA', '\uFEA9', '\uFEAA') }, // Dal
        { '\u0630', new Form('\uFEAB', '\uFEAC', '\uFEAB', '\uFEAC') }, // Thal
        { '\u0631', new Form('\uFEAD', '\uFEAE', '\uFEAD', '\uFEAE') }, // Reh
        { '\u0632', new Form('\uFEAF', '\uFEB0', '\uFEAF', '\uFEB0') }, // Zain
        { '\u0633', new Form('\uFEB1', '\uFEB2', '\uFEB3', '\uFEB4') }, // Seen
        { '\u0634', new Form('\uFEB5', '\uFEB6', '\uFEB7', '\uFEB8') }, // Sheen
        { '\u0635', new Form('\uFEB9', '\uFEBA', '\uFEBB', '\uFEBC') }, // Sad
        { '\u0636', new Form('\uFEBD', '\uFEBE', '\uFEBF', '\uFEC0') }, // Dad
        { '\u0637', new Form('\uFEC1', '\uFEC2', '\uFEC3', '\uFEC4') }, // Tah
        { '\u0638', new Form('\uFEC5', '\uFEC6', '\uFEC7', '\uFEC8') }, // Zah
        { '\u0639', new Form('\uFEC9', '\uFECA', '\uFECB', '\uFECC') }, // Ain
        { '\u063A', new Form('\uFECD', '\uFECE', '\uFECF', '\uFED0') }, // Ghain
        { '\u0640', new Form('\u0640', '\u0640', '\u0640', '\u0640') }, // Tatweel
        { '\u0641', new Form('\uFED1', '\uFED2', '\uFED3', '\uFED4') }, // Feh
        { '\u0642', new Form('\uFED5', '\uFED6', '\uFED7', '\uFED8') }, // Qaf
        { '\u0643', new Form('\uFED9', '\uFEDA', '\uFEDB', '\uFEDC') }, // Kaf
        { '\u0644', new Form('\uFEDD', '\uFEDE', '\uFEDF', '\uFEE0') }, // Lam
        { '\u0645', new Form('\uFEE1', '\uFEE2', '\uFEE3', '\uFEE4') }, // Meem
        { '\u0646', new Form('\uFEE5', '\uFEE6', '\uFEE7', '\uFEE8') }, // Noon
        { '\u0647', new Form('\uFEE9', '\uFEEA', '\uFEEB', '\uFEEC') }, // Heh
        { '\u0648', new Form('\uFEED', '\uFEEE', '\uFEED', '\uFEEE') }, // Waw
        { '\u0649', new Form('\uFEEF', '\uFEF0', '\uFEEF', '\uFEF0') }, // Alef Maksura
        { '\u064A', new Form('\uFEF1', '\uFEF2', '\uFEF3', '\uFEF4') }, // Yeh
    };

    private static bool ConnectsAfter(char c)
    {
        switch (c)
        {
            case '\u0621':
            case '\u0622':
            case '\u0623':
            case '\u0624':
            case '\u0625':
            case '\u0627':
            case '\u0629':
            case '\u062F':
            case '\u0630':
            case '\u0631':
            case '\u0632':
            case '\u0648':
            case '\u0649':
                return false;
            default:
                return Forms.ContainsKey(c);
        }
    }

    private static bool IsTashkeel(char c)
    {
        return (c >= '\u064B' && c <= '\u065F') || c == '\u0670';
    }

    private static bool IsArabicLetter(char c)
    {
        return Forms.ContainsKey(c);
    }

    public static string Fix(string input)
    {
        if (string.IsNullOrEmpty(input)) return input;

        // Handle multi-line text line by line
        if (input.IndexOf('\n') >= 0)
        {
            string[] lines = input.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                lines[i] = FixLine(lines[i]);
            }
            return string.Join("\n", lines);
        }

        return FixLine(input);
    }

    private static string FixLine(string line)
    {
        if (string.IsNullOrEmpty(line)) return line;

        // 1. Strip tashkeel for clean glyph lookup while keeping character array clean,
        //    and merge Lam-Alef ligatures.
        List<char> raw = new List<char>(line.Length);
        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];
            if (!IsTashkeel(c)) raw.Add(c);
        }

        StringBuilder shaped = new StringBuilder(raw.Count);
        for (int i = 0; i < raw.Count; i++)
        {
            char c = raw[i];
            if (!IsArabicLetter(c))
            {
                shaped.Append(c);
                continue;
            }

            bool prevConnects = i > 0 && IsArabicLetter(raw[i - 1]) && ConnectsAfter(raw[i - 1]);

            // Handle Lam-Alef ligatures (لا، لأ، لإ، لآ)
            if (c == '\u0644' && i + 1 < raw.Count)
            {
                char next = raw[i + 1];
                char? ligature = null;
                if (next == '\u0622') ligature = prevConnects ? '\uFEF6' : '\uFEF5';
                else if (next == '\u0623') ligature = prevConnects ? '\uFEF8' : '\uFEF7';
                else if (next == '\u0625') ligature = prevConnects ? '\uFEFA' : '\uFEF9';
                else if (next == '\u0627') ligature = prevConnects ? '\uFEFC' : '\uFEFB';

                if (ligature.HasValue)
                {
                    shaped.Append(ligature.Value);
                    i++; // Skip the Alef
                    continue;
                }
            }

            bool nextIsArabic = i + 1 < raw.Count && IsArabicLetter(raw[i + 1]);
            bool selfConnectsNext = ConnectsAfter(c);
            Form f = Forms[c];

            if (prevConnects && nextIsArabic && selfConnectsNext)
                shaped.Append(f.Medial);
            else if (prevConnects)
                shaped.Append(f.Final);
            else if (nextIsArabic && selfConnectsNext)
                shaped.Append(f.Initial);
            else
                shaped.Append(f.Isolated);
        }

        // 2. Convert logical RTL string into visual LTR order for Unity UI.Text,
        //    keeping LTR runs (digits / English words) in their natural forward order.
        string s = shaped.ToString();
        StringBuilder visual = new StringBuilder(s.Length);
        int idx = s.Length - 1;
        while (idx >= 0)
        {
            char ch = s[idx];
            if (IsLtrChar(ch))
            {
                int end = idx;
                while (idx >= 0 && IsLtrChar(s[idx]))
                {
                    idx--;
                }
                for (int k = idx + 1; k <= end; k++)
                {
                    visual.Append(s[k]);
                }
            }
            else
            {
                visual.Append(MirrorBracket(ch));
                idx--;
            }
        }

        return visual.ToString();
    }

    private static bool IsLtrChar(char c)
    {
        return (c >= '0' && c <= '9') ||
               (c >= 'A' && c <= 'Z') ||
               (c >= 'a' && c <= 'z');
    }

    private static char MirrorBracket(char c)
    {
        switch (c)
        {
            case '(': return ')';
            case ')': return '(';
            case '[': return ']';
            case ']': return '[';
            default: return c;
        }
    }
}
