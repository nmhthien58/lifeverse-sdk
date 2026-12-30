using System;
using System.Globalization;

namespace LifeVerseHub
{
    /// <summary>Trong SDK, thời gian là số mili giây UTC. Chỉ đổi sang chuỗi khi gửi lên server.</summary>
    internal static class GameTime
    {
        internal const long Second = 1000;
        internal const long Day = 86400 * Second;
        /// <summary>Độ lệch đồng hồ được phép, cả về trước và về sau (BR-32).</summary>
        internal const long Tolerance = 300 * Second;

        internal static long Now() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        internal static string ToText(long time) =>
            DateTimeOffset.FromUnixTimeMilliseconds(time).ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);

        internal static bool TryParse(string text, out long time)
        {
            time = 0;
            if (text == null || !text.EndsWith("Z", StringComparison.Ordinal)
                || !DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset value)) return false;
            time = value.ToUnixTimeMilliseconds();
            return true;
        }
    }
}
