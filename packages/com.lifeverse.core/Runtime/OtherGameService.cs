using System.Collections.Generic;
using System.Threading.Tasks;

namespace LifeVerseHub
{
    /// <summary>Đọc thống kê công khai của chính người chơi này ở game LifeVerse khác.</summary>
    public sealed class OtherGameService
    {
        internal OtherGameService() { }

        /// <summary>
        /// Ví dụ GetStatisticsAsync("comtam", 1, "customers_served"). Chưa từng chơi game đó thì nhận 0.
        /// Thống kê riêng tư hoặc không tồn tại thì không có trong kết quả, SDK ghi cảnh báo ra Console.
        /// </summary>
        /// <param name="contractVersion">Phiên bản contract của game kia mà bạn đã xem khi viết đoạn code này.</param>
        public Task<IReadOnlyDictionary<string, double>> GetStatisticsAsync(string gameId, int contractVersion, params string[] names) => throw NotWritten.Yet();
    }
}
