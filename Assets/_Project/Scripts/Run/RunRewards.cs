using System;

namespace Poinpy.Run
{
    /// <summary>
    /// Chốt coin của một ải (GDD §10 #21, #22). Mọi cách kết thúc ải gọi <see cref="TrySettleLoss"/>;
    /// cờ <see cref="Settled"/> chặn cộng coin hai lần (vd. Game Over rồi bấm Về sảnh).
    /// Công thức thắng chỉ viết sẵn cho Phase 2.
    /// </summary>
    public class RunRewards
    {
        private const double Epsilon = 1e-6;

        public bool Settled { get; private set; }
        public int CoinsAwarded { get; private set; }

        /// <summary>Thua: <c>floor((coinNhặt + điểm/pointsPerFruitCoin) × (1 + buffCoinSkin))</c> (#22).</summary>
        public static int LossCoins(int coinsPicked, double score, float skinCoinBonus, int pointsPerFruitCoin)
        {
            var pointCoins = pointsPerFruitCoin > 0 ? score / pointsPerFruitCoin : 0d;
            return Floor((coinsPicked + pointCoins) * (1d + skinCoinBonus));
        }

        /// <summary>Thắng cả run: thêm buff roguelike và hệ số ×<paramref name="fullRunMultiplier"/> (#21).</summary>
        public static int WinCoins(int coinsPicked, double score, float skinCoinBonus, float roguelikeCoinBonus,
            int pointsPerFruitCoin, float fullRunMultiplier)
        {
            var pointCoins = pointsPerFruitCoin > 0 ? score / pointsPerFruitCoin : 0d;
            return Floor((coinsPicked + pointCoins) * (1d + skinCoinBonus + roguelikeCoinBonus) * fullRunMultiplier);
        }

        /// <returns>false nếu đã chốt rồi (không tính lại, <paramref name="coins"/> = 0).</returns>
        public bool TrySettleLoss(int coinsPicked, double score, float skinCoinBonus, int pointsPerFruitCoin, out int coins)
        {
            if (Settled)
            {
                coins = 0;
                return false;
            }

            Settled = true;
            coins = LossCoins(coinsPicked, score, skinCoinBonus, pointsPerFruitCoin);
            CoinsAwarded = coins;
            return true;
        }

        private static int Floor(double value) => (int)Math.Max(0d, Math.Floor(value + Epsilon));
    }
}
