namespace Poinpy.Run
{
    /// <summary>Chốt thưởng một run (đúng một lần). Solo: <see cref="RunRewards"/>; Co-op: bộ chốt theo run id bọc quanh nó.</summary>
    public interface IRunRewards
    {
        bool Settled { get; }
        int CoinsAwarded { get; }
        int BadgesAwarded { get; }

        bool TrySettleLoss(int coinsPicked, double score, float skinCoinBonus, int pointsPerFruitCoin, out int coins);

        bool TrySettleWin(int coinsPicked, double score, float skinCoinBonus, float roguelikeCoinBonus, int pointsPerFruitCoin,
            float fullRunMultiplier, int badgesPerWin, out int coins, out int badges);
    }
}
