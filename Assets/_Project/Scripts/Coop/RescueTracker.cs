namespace Poinpy.Coop
{
    /// <summary>Quan sát một người ở mỗi tick vật lý để đếm "cứu bạn".</summary>
    public struct RescueSample
    {
        public bool Grounded;
        /// <summary>Đang bị dây giữ (người kia neo trên đất, dây căng, bản thân không đứng đất).</summary>
        public bool Hanging;
        /// <summary>Dưới vạch rơi của riêng mình.</summary>
        public bool BelowFallLine;
        /// <summary>Hết lượt phóng.</summary>
        public bool OutOfLaunches;
        /// <summary>Đang rơi (vận tốc y &lt; 0).</summary>
        public bool Falling;
        /// <summary>Đang gục (chết do bẫy/quái hoặc rơi không được giữ).</summary>
        public bool Downed;
    }

    /// <summary>
    /// Đếm "cứu bạn" (PHASE5_PLAN Q7, GDD §10 #75): người treo đã xuống dưới vạch rơi của mình (hoặc hết lượt và đang rơi)
    /// rồi đáp an toàn nhờ dây = 1 lần cứu. Mỗi lần treo tính tối đa 1. Thuần logic.
    /// </summary>
    public class RescueTracker
    {
        public const int PlayerCount = 2;

        private readonly bool[] armed = new bool[PlayerCount];

        public int Rescues { get; private set; }

        /// <summary>Người <paramref name="index"/> đã "đủ điều kiện" được cứu và đang chờ đáp.</summary>
        public bool IsArmed(int index) => armed[index];

        /// <returns>true nếu tick này vừa tính thêm một lần cứu cho người <paramref name="index"/>.</returns>
        public bool Update(int index, in RescueSample sample)
        {
            if (sample.Downed)
            {
                armed[index] = false;
                return false;
            }

            if (sample.Grounded)
            {
                if (!armed[index]) return false;
                armed[index] = false;
                Rescues++;
                return true;
            }

            if (sample.Hanging && (sample.BelowFallLine || (sample.OutOfLaunches && sample.Falling)))
                armed[index] = true;
            return false;
        }

        /// <summary>Hồi sinh đội / sang ải mới: bỏ trạng thái chờ (số cứu của cả run giữ nguyên).</summary>
        public void ClearArmed()
        {
            for (var i = 0; i < PlayerCount; i++) armed[i] = false;
        }

        public void Reset()
        {
            ClearArmed();
            Rescues = 0;
        }
    }
}
