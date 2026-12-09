using System.Globalization;
using System.Text;

namespace ARHunt.Core
{
    /// <summary>
    /// Answer check: trim, lower-case (invariant), drop spaces, hyphens, underscores and dots,
    /// then compare with each accepted answer normalised the same way.
    /// "17 m", "17m" and "17" all match if "17" or "17m" is accepted.
    /// </summary>
    public static class AnswerMatcher
    {
        public static string Normalize(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new StringBuilder(s.Length);
            foreach (char c in s.Trim().ToLower(CultureInfo.InvariantCulture))
            {
                if (char.IsWhiteSpace(c) || c == '-' || c == '_' || c == '.') continue;
                sb.Append(c);
            }
            return sb.ToString();
        }

        public static bool IsMatch(string input, string[] accepted)
        {
            string given = Normalize(input);
            if (given.Length == 0 || accepted == null) return false;
            foreach (var a in accepted)
            {
                string want = Normalize(a);
                if (want.Length == 0) continue;
                if (given == want) return true;
                // "17m" accepted also allows "17", and "17" allows "17m" (unit suffix).
                if (UnitVariant(given, want)) return true;
            }
            return false;
        }

        static bool UnitVariant(string given, string want)
        {
            string g = StripTrailingLetters(given), w = StripTrailingLetters(want);
            return g.Length > 0 && w.Length > 0 && g == w && IsNumber(g)
                   && (g == given || w == want) && (given.Length - g.Length <= 2) && (want.Length - w.Length <= 2);
        }

        static string StripTrailingLetters(string s)
        {
            int end = s.Length;
            while (end > 0 && char.IsLetter(s[end - 1])) end--;
            return s.Substring(0, end);
        }

        static bool IsNumber(string s)
        {
            foreach (char c in s) if (!char.IsDigit(c)) return false;
            return s.Length > 0;
        }

        public static bool HasAnyAnswer(string[] accepted)
        {
            if (accepted == null) return false;
            foreach (var a in accepted) if (Normalize(a).Length > 0) return true;
            return false;
        }
    }
}
