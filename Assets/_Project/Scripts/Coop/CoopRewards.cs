using Poinpy.Run;

namespace Poinpy.Coop
{
    /// <summary>
    /// Chốt coin Co-op (PHASE5_PLAN Q9, GDD §10 #75): công thức #21/#22 áp trên <b>điểm đội</b> + coin nhặt của cả đội
    /// (không chia đôi). Mỗi máy truyền buff coin của skin mình: 1 máy = skin P1; online = mỗi máy một lần với skin của mình.
    /// Chốt đúng một lần cho mỗi run id (chống cộng hai lần khi nhận lại kết quả).
    /// </summary>
    public class CoopRewards
    {
        private readonly RunRewards inner = new RunRewards();

        public int SettledRunId { get; private set; } = -1;
        public bool Settled => inner.Settled;
        public bool Won => inner.Won;
        public int CoinsAwarded => inner.CoinsAwarded;
        public int BadgesAwarded => inner.BadgesAwarded;

        public bool TrySettleLoss(int runId, int teamCoinsPicked, double teamScore, float skinCoinBonus, int pointsPerFruitCoin,
            out int coins)
        {
            coins = 0;
            if (runId == SettledRunId) return false;
            if (!inner.TrySettleLoss(teamCoinsPicked, teamScore, skinCoinBonus, pointsPerFruitCoin, out coins)) return false;
            SettledRunId = runId;
            return true;
        }

        public bool TrySettleWin(int runId, int teamCoinsPicked, double teamScore, float skinCoinBonus, float roguelikeCoinBonus,
            int pointsPerFruitCoin, float fullRunMultiplier, int badgesPerWin, out int coins, out int badges)
        {
            coins = 0;
            badges = 0;
            if (runId == SettledRunId) return false;
            if (!inner.TrySettleWin(teamCoinsPicked, teamScore, skinCoinBonus, roguelikeCoinBonus, pointsPerFruitCoin,
                    fullRunMultiplier, badgesPerWin, out coins, out badges)) return false;
            SettledRunId = runId;
            return true;
        }
    }
}
