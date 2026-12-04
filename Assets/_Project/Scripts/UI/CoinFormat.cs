using System.Globalization;

namespace Poinpy.UI
{
    /// <summary>
    /// Số coin hiển thị gọn: dưới <see cref="ShortThreshold"/> in đủ (9999); lớn hơn rút gọn 1 chữ số thập phân,
    /// làm tròn XUỐNG để không hiện nhiều hơn số đang có (12 599 → 12.5K, 1 250 000 → 1.2M), bỏ ".0" (10K).
    /// </summary>
    public static class CoinFormat
    {
        public const int ShortThreshold = 10000;

        private static readonly (long Unit, string Suffix)[] Units =
        {
            (1_000_000_000L, "B"),
            (1_000_000L, "M"),
            (1_000L, "K"),
        };

        public static string Short(long value)
        {
            if (value < 0) return "-" + Short(-value);
            if (value < ShortThreshold) return value.ToString(CultureInfo.InvariantCulture);

            foreach (var (unit, suffix) in Units)
            {
                if (value < unit) continue;
                var tenths = value * 10 / unit; // làm tròn xuống tới 0.1
                var text = tenths % 10 == 0
                    ? (tenths / 10).ToString(CultureInfo.InvariantCulture)
                    : (tenths / 10).ToString(CultureInfo.InvariantCulture) + "." + (tenths % 10).ToString(CultureInfo.InvariantCulture);
                return text + suffix;
            }
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
