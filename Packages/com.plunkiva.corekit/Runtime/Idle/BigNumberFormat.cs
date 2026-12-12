using System;
using System.Globalization;

namespace Plunkiva.Core.Idle
{
    /// <summary>
    /// Short display of big numbers: 999 · 1.23K · 12.3K · 123K · 4.8M · 3.1B · 7.5T · 1aa · 2.5ab … zz, then scientific.
    /// 3 significant digits, truncated (never rounded up), so the player never sees "1K" while holding 999.6.
    /// </summary>
    public static class BigNumberFormat
    {
        private static readonly string[] NamedSuffixes = { "", "K", "M", "B", "T" };
        private const int LetterCount = 26;

        /// <param name="smallValueDecimals">Decimals for values below 1000 (0 for balances, 1 for rates like "0.5/s").</param>
        public static string Format(BigNumber value, int smallValueDecimals = 0)
        {
            if (value.IsZero) return "0";
            if (value.Sign < 0) return "-" + Format(-value, smallValueDecimals);
            if (value.Exponent < 3)
                return Truncate(value.ToDouble(), Math.Max(0, smallValueDecimals)).ToString(FormatFor(smallValueDecimals), CultureInfo.InvariantCulture);
            long tier = value.Exponent / 3;
            string suffix = Suffix(tier);
            if (suffix == null)
                return Truncate(value.Mantissa, 2).ToString("0.##", CultureInfo.InvariantCulture) + "e" + value.Exponent.ToString(CultureInfo.InvariantCulture);
            double scaled = value.Mantissa * Math.Pow(10, value.Exponent - tier * 3);
            int decimals = scaled < 10 ? 2 : scaled < 100 ? 1 : 0;
            return Truncate(scaled, decimals).ToString(FormatFor(decimals), CultureInfo.InvariantCulture) + suffix;
        }

        /// <summary>Suffix for a power-of-1000 tier: 1 → K … 4 → T, 5 → aa, 6 → ab … null beyond "zz".</summary>
        public static string Suffix(long tier)
        {
            if (tier < NamedSuffixes.Length) return NamedSuffixes[Math.Max(0, (int)tier)];
            long index = tier - NamedSuffixes.Length;
            if (index >= LetterCount * LetterCount) return null;
            return new string(new[] { (char)('a' + index / LetterCount), (char)('a' + index % LetterCount) });
        }

        private static string FormatFor(int decimals) => decimals <= 0 ? "0" : "0." + new string('#', decimals);

        private static double Truncate(double v, int decimals)
        {
            double f = Math.Pow(10, decimals);
            return Math.Floor(v * f + 1e-7) / f; // bias keeps 1.23 (1.2299999…) from becoming 1.22
        }
    }
}
