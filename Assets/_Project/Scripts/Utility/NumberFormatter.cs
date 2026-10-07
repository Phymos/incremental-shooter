// ─────────────────────────────────────────────────────────────────────────────
// NumberFormatter.cs  –  Büyük sayıları K / M / B / T formatına çevirir
// ─────────────────────────────────────────────────────────────────────────────
// İnkremental oyunlarda sayılar katlanarak büyür.
// Bu yardımcı sınıf UI'da okunabilir kısa formatlar üretir.
// ─────────────────────────────────────────────────────────────────────────────

namespace IncrementalShooter.Utility
{
    public static class NumberFormatter
    {
        private static readonly string[] Suffixes =
        {
            "",    // < 1 000
            "K",   // Kilo       10^3
            "M",   // Mega       10^6
            "B",   // Billion    10^9
            "T",   // Trillion   10^12
            "Qa",  // Quadr.     10^15
            "Qi",  // Quint.     10^18
            "Sx",  // Sext.      10^21
            "Sp",  // Sept.      10^24
            "Oc",  // Oct.       10^27
            "No",  // Non.       10^30
            "Dc",  // Dec.       10^33
            "Ud",  // Undec.     10^36
            "Dd",  // Duodec.    10^39
        };

        /// <summary>
        /// Sayıyı kısa biçimde döndürür.
        /// Örnekler: 1500 → "1.50K",  3_400_000 → "3.40M"
        /// </summary>
        public static string Format(double value)
        {
            if (double.IsInfinity(value) || double.IsNaN(value))
                return "∞";

            bool negative = value < 0;
            if (negative) value = -value;

            if (value < 1000)
            {
                // Tam sayıya yakınsa ondalık gösterme
                string fmt = value % 1 < 0.01 ? $"{value:F0}" : $"{value:F1}";
                return negative ? $"-{fmt}" : fmt;
            }

            int tier = 0;
            while (value >= 1000 && tier < Suffixes.Length - 1)
            {
                value /= 1000;
                tier++;
            }

            string result = $"{value:F2}{Suffixes[tier]}";
            return negative ? $"-{result}" : result;
        }

        /// <summary>
        /// Tam maliyet gösterimi: "1.50K Gold"
        /// </summary>
        public static string FormatCost(double cost)
        {
            return $"{Format(cost)} Gold";
        }

        /// <summary>
        /// DPS gösterimi: "3.40K DPS"
        /// </summary>
        public static string FormatDps(double dps)
        {
            return $"{Format(dps)} DPS";
        }
    }
}
