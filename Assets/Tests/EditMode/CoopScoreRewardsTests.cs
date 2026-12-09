using System.Collections.Generic;
using NUnit.Framework;
using Poinpy.Coop;
using Poinpy.Core;
using Poinpy.Run;
using UnityEngine;

namespace Poinpy.Tests
{
    /// <summary>Điểm đội, coin Co-op, chọn mục tiêu boss, buff RopeRange có trần, chuỗi vi/en (PHASE5_PLAN 5a).</summary>
    public class CoopScoreRewardsTests
    {
        // ---------------- TeamScore ----------------

        [Test]
        public void TeamMultiplier_StartsAtOne_GrowsPerRescue_CapsAtOnePointFive()
        {
            Assert.AreEqual(1f, TeamScore.Multiplier(0, 0.1f, 1.5f), 1e-5f);
            Assert.AreEqual(1.3f, TeamScore.Multiplier(3, 0.1f, 1.5f), 1e-5f);
            Assert.AreEqual(1.5f, TeamScore.Multiplier(5, 0.1f, 1.5f), 1e-5f);
            Assert.AreEqual(1.5f, TeamScore.Multiplier(50, 0.1f, 1.5f), 1e-5f);
            Assert.AreEqual(1f, TeamScore.Multiplier(-2, 0.1f, 1.5f), 1e-5f);
        }

        [Test]
        public void TeamTotal_IsSumTimesMultiplier_PlayersKeepOwnScores()
        {
            var team = new TeamScore(0.1f, 1.5f);
            team.SetPlayerScore(0, 300);
            team.SetPlayerScore(1, 100);
            Assert.AreEqual(400d, team.Total, 1e-6);
            team.AddRescue();
            team.AddRescue();
            Assert.AreEqual(480d, team.Total, 1e-6);
            Assert.AreEqual(480, team.DisplayTotal);
            Assert.AreEqual(300d, team.PlayerScore(0));
            Assert.AreEqual(100d, team.PlayerScore(1));
        }

        [Test]
        public void TeamTotal_DisplayFloors_AndResetClears()
        {
            var team = new TeamScore(0.1f, 1.5f);
            team.SetPlayerScore(0, 37.5);
            team.SetPlayerScore(1, 10);
            team.AddRescue();
            Assert.AreEqual(52.25, team.Total, 1e-6);
            Assert.AreEqual(52, team.DisplayTotal);
            team.Reset();
            Assert.AreEqual(0, team.DisplayTotal);
            Assert.AreEqual(1f, team.CurrentMultiplier, 1e-5f);
        }

        [Test]
        public void TeamScore_UsesBalanceDefaults()
        {
            var b = ScriptableObject.CreateInstance<GameBalance>();
            try
            {
                Assert.AreEqual(1.5f, TeamScore.Multiplier(100, b.teamRescueBonusPerSave, b.teamMultiplierCap), 1e-5f);
            }
            finally
            {
                Object.DestroyImmediate(b);
            }
        }

        // ---------------- CoopRewards ----------------

        [Test]
        public void Rewards_Loss_UsesTeamScoreAndSharedCoins_SettlesOncePerRun()
        {
            var r = new CoopRewards();
            // (20 coin + 480/100) × (1 + 0.1) = 27.28 → 27
            Assert.IsTrue(r.TrySettleLoss(1, 20, 480d, 0.1f, 100, out var coins));
            Assert.AreEqual(27, coins);
            Assert.AreEqual(27, r.CoinsAwarded);
            Assert.IsFalse(r.TrySettleLoss(1, 20, 480d, 0.1f, 100, out var again));
            Assert.AreEqual(0, again);
            Assert.AreEqual(1, r.SettledRunId);
        }

        [Test]
        public void Rewards_Win_AppliesRoguelikeBonusDoubleAndBadges()
        {
            var r = new CoopRewards();
            // (10 + 600/100) × (1 + 0 + 0.2) × 2 = 38.4 → 38
            Assert.IsTrue(r.TrySettleWin(7, 10, 600d, 0f, 0.2f, 100, 2f, 1, out var coins, out var badges));
            Assert.AreEqual(38, coins);
            Assert.AreEqual(1, badges);
            Assert.IsTrue(r.Won);
        }

        [Test]
        public void Rewards_OnlineEachMachineGetsSameBase_TimesOwnSkinBuff()
        {
            var host = new CoopRewards();
            var guest = new CoopRewards();
            host.TrySettleLoss(3, 20, 480d, 0f, 100, out var hostCoins);
            guest.TrySettleLoss(3, 20, 480d, 0.2f, 100, out var guestCoins);
            Assert.AreEqual(24, hostCoins);   // 24.8
            Assert.AreEqual(29, guestCoins);  // 24.8 × 1.2 = 29.76
        }

        [Test]
        public void Rewards_OneInstanceSettlesOnlyOnce_EvenWithDifferentRunId()
        {
            // Một CoopRewards = một run: sau khi chốt, run khác dùng đối tượng mới (cờ Settled của RunRewards).
            var r = new CoopRewards();
            Assert.IsTrue(r.TrySettleLoss(1, 5, 0d, 0f, 100, out _));
            Assert.IsFalse(r.TrySettleLoss(2, 5, 0d, 0f, 100, out var coins));
            Assert.AreEqual(0, coins);
        }

        // ---------------- BossTargetSelector ----------------

        [Test]
        public void BossTarget_AlternatesP1P2_StartingWithP1()
        {
            var s = new BossTargetSelector();
            Assert.AreEqual(0, s.NextTarget(3));
            Assert.AreEqual(1, s.NextTarget(3));
            Assert.AreEqual(0, s.NextTarget(3));
        }

        [Test]
        public void BossTarget_SkipsDownedPlayer_AndReturnsMinusOneWhenNoneAlive()
        {
            var s = new BossTargetSelector();
            Assert.AreEqual(1, s.NextTarget(2));
            Assert.AreEqual(1, s.NextTarget(2), "P1 gục → vẫn nhắm P2");
            Assert.AreEqual(-1, s.NextTarget(0));
            Assert.AreEqual(0, s.NextTarget(3), "lượt cuối là P2 → kế tiếp là P1");
        }

        [Test]
        public void BossTarget_HighestPlayer_PicksHigherAlive_TieGoesToP1()
        {
            Assert.AreEqual(1, BossTargetSelector.HighestPlayer(2f, 5f, 3));
            Assert.AreEqual(0, BossTargetSelector.HighestPlayer(5f, 2f, 3));
            Assert.AreEqual(0, BossTargetSelector.HighestPlayer(3f, 3f, 3));
            Assert.AreEqual(0, BossTargetSelector.HighestPlayer(1f, 9f, 1), "P2 gục → P1");
            Assert.AreEqual(1, BossTargetSelector.HighestPlayer(9f, 1f, 2));
            Assert.AreEqual(-1, BossTargetSelector.HighestPlayer(9f, 1f, 0));
        }

        // ---------------- Buff RopeRange có trần ----------------

        private static BuffRules Rules(int ropeCap) => new BuffRules(1f, 2.5f, 1, 1, 2, 0.2f, 0.2f, ropeCap);

        [Test]
        public void RopeRange_StacksUpToCap_ThenNoLongerOffered()
        {
            var buffs = new RunBuffs(Rules(3));
            for (var i = 0; i < 3; i++)
            {
                Assert.IsTrue(buffs.CanOffer(BuffEffect.RopeRange), $"lần {i + 1}");
                Assert.IsTrue(buffs.Add(BuffEffect.RopeRange));
            }
            Assert.IsFalse(buffs.CanOffer(BuffEffect.RopeRange));
            Assert.IsFalse(buffs.Add(BuffEffect.RopeRange));
            Assert.AreEqual(0.6f, buffs.RopeRangeBonus, 1e-5f);
        }

        [Test]
        public void RopeRange_DefaultRulesHaveNoCap_ForBackwardCompatibility()
        {
            var buffs = new RunBuffs(new BuffRules(1f, 2.5f, 1, 1, 2, 0.2f, 0.2f));
            for (var i = 0; i < 6; i++) Assert.IsTrue(buffs.Add(BuffEffect.RopeRange));
            Assert.AreEqual(1.2f, buffs.RopeRangeBonus, 1e-4f);
        }

        [Test]
        public void BuffPool_CoopPoolContainsRopeRangeUntilCap()
        {
            var created = new List<Object>();
            try
            {
                var pool = new List<RoguelikeBuff>();
                foreach (var effect in new[] { BuffEffect.LaunchHeight, BuffEffect.RopeRange })
                {
                    var buff = ScriptableObject.CreateInstance<RoguelikeBuff>();
                    buff.effect = effect;
                    buff.coopAllowed = true;
                    buff.soloAllowed = effect != BuffEffect.RopeRange;
                    created.Add(buff);
                    pool.Add(buff);
                }

                var owned = new RunBuffs(Rules(1));
                var before = BuffPool.Draw(pool, owned, BuffMode.Coop, 3, new SeededRandom(1));
                Assert.IsTrue(before.Exists(b => b.effect == BuffEffect.RopeRange));
                Assert.IsFalse(BuffPool.Draw(pool, owned, BuffMode.Solo, 3, new SeededRandom(1)).Exists(b => b.effect == BuffEffect.RopeRange));

                owned.Add(BuffEffect.RopeRange);
                var after = BuffPool.Draw(pool, owned, BuffMode.Coop, 3, new SeededRandom(1));
                Assert.IsFalse(after.Exists(b => b.effect == BuffEffect.RopeRange), "đạt trần → không rút nữa");
            }
            finally
            {
                foreach (var o in created) Object.DestroyImmediate(o);
            }
        }

        [Test]
        public void BuffRules_FromBalance_TakesRopeCapFromGameBalance()
        {
            var b = ScriptableObject.CreateInstance<GameBalance>();
            try
            {
                Assert.AreEqual(b.coopRopeRangeStackCap, BuffRules.FromBalance(b).RopeRangeCap);
            }
            finally
            {
                Object.DestroyImmediate(b);
            }
        }

        // ---------------- Chuỗi vi/en coop.* ----------------

        [Test]
        public void CoopStrings_ExistInBothLanguages_AndFormatsAreValid()
        {
            var asset = Resources.Load<TextAsset>(Localization.ResourcePath);
            Assert.IsNotNull(asset);
            var table = LocalizationTable.Parse(asset.text);
            var keys = new[]
            {
                "coop.mode.one_device", "coop.mode.two_devices", "coop.player1", "coop.player2", "coop.hud.team",
                "coop.hud.multiplier", "coop.hud.rescues", "coop.rescue", "coop.downed", "coop.revived_beside",
                "coop.intro.line1", "coop.intro.line2", "coop.skin.pick_p2", "coop.pause.online_note",
                "coop.reconnect.wait", "coop.reconnect.lost", "coop.result.team_score",
            };
            foreach (var key in keys)
            {
                foreach (var lang in new[] { "vi", "en" })
                {
                    Assert.IsTrue(table.TryGet(lang, key, out var text), $"{key} thiếu {lang}");
                    Assert.IsNotEmpty(text, $"{key} {lang} rỗng");
                }
            }

            table.TryGet("vi", "coop.hud.multiplier", out var vi);
            table.TryGet("en", "coop.reconnect.wait", out var en);
            Assert.AreEqual("Đội ×1.3", string.Format(vi, "1.3"));
            Assert.AreEqual("Waiting for your partner to reconnect… 7s", string.Format(en, 7));
        }
    }
}
