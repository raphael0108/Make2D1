using NUnit.Framework;
using Poinpy.Coop;
using Poinpy.Core;
using Poinpy.Meta;

namespace Poinpy.Tests.EditMode
{
    /// <summary>5e-2b: cầu nối điểm đội, chốt coin theo run id, Co-op không ghi Xếp hạng (Q14).</summary>
    public class CoopTeamRulesTests
    {
        [Test]
        public void TeamScoring_CombinesPlayerScoresWithRescueMultiplier()
        {
            var scoring = new CoopTeamScoring(0.1f, 1.5f);
            Assert.AreEqual(300d, scoring.Combine(new[] { 100d, 200d }), 1e-6);
            scoring.AddRescue();
            scoring.AddRescue();
            Assert.AreEqual(2, scoring.Rescues);
            Assert.AreEqual(360d, scoring.Combine(new[] { 100d, 200d }), 1e-6);
            for (var i = 0; i < 20; i++) scoring.AddRescue();
            Assert.AreEqual(450d, scoring.Combine(new[] { 100d, 200d }), 1e-6, "Hệ số bị chặn ở 1.5.");
        }

        [Test]
        public void RunRewards_SettlesOncePerRunId_OnTeamScore()
        {
            var rewards = new CoopRunRewards(() => 7);
            Assert.IsTrue(rewards.TrySettleLoss(3, 1000d, 0f, 100, out var coins));
            Assert.AreEqual(13, coins, "3 coin nhặt + 1000 điểm / 100.");
            Assert.IsTrue(rewards.Settled);
            Assert.IsFalse(rewards.TrySettleLoss(3, 1000d, 0f, 100, out var again), "Cùng run id không được cộng hai lần.");
            Assert.AreEqual(0, again);
        }

        [Test]
        public void RunRecorder_UnrankedRun_SkipsLeaderboard_ButCountsStats()
        {
            var data = new SaveData();
            var result = RunRecorder.Apply(data, null, new RunSummary(900, 0, true, "Classic_Cat", ranked: false), 10, null, _ => false);
            Assert.AreEqual(0, data.leaderboard.Count);
            Assert.AreEqual(-1, result.Rank);
            Assert.IsFalse(result.NewRecord);
            Assert.AreEqual(1, data.stats.runsPlayed);
            Assert.AreEqual(1, data.stats.runsWon);
        }
    }
}
