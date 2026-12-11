using System;
using System.Collections.Generic;
using System.Text;

namespace Glanceline.Core
{
    /// <summary>Arcade-style three-letter initials with a small block list for a public booth.</summary>
    public static class InitialsFilter
    {
        public const int Length = 3;
        public const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";

        private static readonly HashSet<string> Blocked = new HashSet<string>(StringComparer.Ordinal)
        {
            "ASS", "AZZ", "CUM", "CNT", "COC", "COK", "DIC", "DIK", "DCK", "FAG", "FCK", "FKN", "FKU",
            "FUC", "FUK", "FUX", "JIZ", "KKK", "KYS", "NGA", "NGR", "NIG", "NAZ", "SEX", "SHT", "TIT",
            "TWT", "VAG", "WTF", "XXX"
        };

        /// <summary>Upper-cases, drops anything outside A-Z, pads with 'A' and trims to three letters.</summary>
        public static string Normalize(string raw)
        {
            var sb = new StringBuilder(Length);
            if (raw != null)
            {
                foreach (char ch in raw.ToUpperInvariant())
                {
                    if (ch >= 'A' && ch <= 'Z')
                    {
                        sb.Append(ch);
                        if (sb.Length == Length)
                        {
                            break;
                        }
                    }
                }
            }

            while (sb.Length < Length)
            {
                sb.Append('A');
            }

            return sb.ToString();
        }

        public static bool IsAllowed(string initials, IEnumerable<string> extraBlocked = null)
        {
            string n = Normalize(initials);
            if (Blocked.Contains(n))
            {
                return false;
            }

            if (extraBlocked != null)
            {
                foreach (var x in extraBlocked)
                {
                    if (!string.IsNullOrEmpty(x) && Normalize(x) == n)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        /// <summary>Cycles one letter forward or backward through A-Z.</summary>
        public static char Step(char letter, int delta)
        {
            int i = Alphabet.IndexOf(char.ToUpperInvariant(letter));
            if (i < 0)
            {
                i = 0;
            }

            int n = Alphabet.Length;
            i = ((i + delta) % n + n) % n;
            return Alphabet[i];
        }
    }
}
