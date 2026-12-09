using System;

namespace Poinpy.Coop
{
    /// <summary>
    /// Điểm đội (GDD §10 #3): <c>tổng điểm 2 người × min(1 + perSave × số cứu, cap)</c>. Điểm từng người giữ riêng
    /// (độ cao tính riêng từng người, nhân combo của người đó – do <c>ScoreCalculator</c> mỗi người lo).
    /// </summary>
    public class TeamScore
    {
        public const int PlayerCount = 2;

        private readonly float bonusPerSave;
        private readonly float multiplierCap;
        private readonly double[] playerScores = new double[PlayerCount];

        public int Rescues { get; private set; }

        public TeamScore(float bonusPerSave, float multiplierCap)
        {
            this.bonusPerSave = Math.Max(0f, bonusPerSave);
            this.multiplierCap = Math.Max(1f, multiplierCap);
        }

        public static float Multiplier(int rescues, float bonusPerSave, float multiplierCap) =>
            Math.Min(Math.Max(1f, multiplierCap), 1f + Math.Max(0, rescues) * Math.Max(0f, bonusPerSave));

        public float CurrentMultiplier => Multiplier(Rescues, bonusPerSave, multiplierCap);

        public double PlayerScore(int index) => playerScores[index];

        public double SumOfPlayers => playerScores[0] + playerScores[1];

        /// <summary>Hệ số làm tròn 4 chữ số (bỏ sai số float: 1.3f × 100 = 130.00001 / 129.99999).</summary>
        public double Total => SumOfPlayers * Math.Round((double)CurrentMultiplier, 4);

        /// <summary>Hiển thị: làm tròn xuống như <c>ScoreCalculator.DisplayScore</c>.</summary>
        public int DisplayTotal => (int)Math.Floor(Total + 1e-6);

        /// <summary>Đặt điểm tổng hiện tại của người <paramref name="index"/> (lấy từ ScoreCalculator.Total của người đó).</summary>
        public void SetPlayerScore(int index, double score) => playerScores[index] = Math.Max(0d, score);

        public void AddRescue() => Rescues++;

        public void Reset()
        {
            Rescues = 0;
            playerScores[0] = playerScores[1] = 0d;
        }
    }
}
