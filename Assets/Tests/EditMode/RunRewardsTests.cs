using NUnit.Framework;
using Poinpy.Run;

namespace Poinpy.Tests
{
    /// <summary>Coin cuối ải GDD §10 #21, #22 và chốt đúng một lần.</summary>
    public class RunRewardsTests
    {
        [Test]
        public void Loss_NoBuff_CoinsPlusScoreOver100_Floored()
        {
            // (3 + 250/100) = 5.5 → 5
            Assert.AreEqual(5, RunRewards.LossCoins(3, 250d, 0f, 100));
        }

        [Test]
        public void Loss_ScoreFractionNotRoundedSeparately()
        {
            // 1 + 0.5 = 1.5 → 1 (làm tròn riêng 50/100 lên 1 sẽ ra 2)
            Assert.AreEqual(1, RunRewards.LossCoins(1, 50d, 0f, 100));
            Assert.AreEqual(0, RunRewards.LossCoins(0, 99d, 0f, 100));
            Assert.AreEqual(1, RunRewards.LossCoins(0, 100d, 0f, 100));
            Assert.AreEqual(1, RunRewards.LossCoins(1, 0d, 0f, 100));
        }

        [Test]
        public void Loss_AppliesSkinBuffOnly()
        {
            // (10 + 0) × 1.10 = 11
            Assert.AreEqual(11, RunRewards.LossCoins(10, 0d, 0.10f, 100));
            // (2 + 3) × 1.05 = 5.25 → 5
            Assert.AreEqual(5, RunRewards.LossCoins(2, 300d, 0.05f, 100));
        }

        [Test]
        public void Loss_Zero_WhenNothingEarned()
        {
            Assert.AreEqual(0, RunRewards.LossCoins(0, 0d, 0.10f, 100));
        }

        [Test]
        public void Win_AddsRoguelikeBuffAndDoubles()
        {
            // (10 + 5) × (1 + 0.05 + 0.10) × 2 = 34.5 → 34
            Assert.AreEqual(34, RunRewards.WinCoins(10, 500d, 0.05f, 0.10f, 100, 2f));
        }

        [Test]
        public void Settle_OnlyOnce()
        {
            var rewards = new RunRewards();
            Assert.IsTrue(rewards.TrySettleLoss(4, 200d, 0f, 100, out var first));
            Assert.AreEqual(6, first);
            Assert.IsTrue(rewards.Settled);
            Assert.AreEqual(6, rewards.CoinsAwarded);

            Assert.IsFalse(rewards.TrySettleLoss(40, 9000d, 0f, 100, out var second));
            Assert.AreEqual(0, second);
            Assert.AreEqual(6, rewards.CoinsAwarded);
        }
    }
}
