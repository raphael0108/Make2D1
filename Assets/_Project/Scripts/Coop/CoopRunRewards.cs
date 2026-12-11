using System;
using Poinpy.Run;

namespace Poinpy.Coop
{
    /// <summary>Gắn <see cref="CoopRewards"/> (chốt đúng một lần theo run id, trên điểm đội – Q9) vào <c>GameFlowController.Rewards</c>.</summary>
    public sealed class CoopRunRewards : IRunRewards
    {
        private readonly CoopRewards inner = new CoopRewards();
        private readonly Func<int> runId;

        public CoopRunRewards(Func<int> runId) => this.runId = runId;

        public bool Settled => inner.Settled;
        public int CoinsAwarded => inner.CoinsAwarded;
        public int BadgesAwarded => inner.BadgesAwarded;

        public bool TrySettleLoss(int coinsPicked, double score, float skinCoinBonus, int pointsPerFruitCoin, out int coins) =>
            inner.TrySettleLoss(runId(), coinsPicked, score, skinCoinBonus, pointsPerFruitCoin, out coins);

        public bool TrySettleWin(int coinsPicked, double score, float skinCoinBonus, float roguelikeCoinBonus, int pointsPerFruitCoin,
            float fullRunMultiplier, int badgesPerWin, out int coins, out int badges) =>
            inner.TrySettleWin(runId(), coinsPicked, score, skinCoinBonus, roguelikeCoinBonus, pointsPerFruitCoin, fullRunMultiplier,
                badgesPerWin, out coins, out badges);
    }
}
