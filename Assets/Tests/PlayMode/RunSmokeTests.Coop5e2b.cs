using System.Collections;
using NUnit.Framework;
using Poinpy.Coop;
using Poinpy.Core;
using Poinpy.Gameplay;
using Poinpy.Run;
using UnityEngine;
using UnityEngine.TestTools;

namespace Poinpy.Tests.PlayMode
{
    /// <summary>5e-2b – luật đội: điểm/combo riêng, điểm đội + coin + cứu, buff cả đội, Co-op không ghi Xếp hạng, boss nhắm luân phiên. Seed ghim, đứng yên (không bot phóng) nên không phụ thuộc fps.</summary>
    public partial class RunSmokeTests
    {
        private const int CoopRulesSeed = 315184509;

        /// <summary>Hub → CoopGame với seed ghim; P2 do bot điều khiển nhưng bot không phóng khi đứng yên đủ lâu → tắt bot để hai người đứng yên.</summary>
        private static IEnumerator EnterCoopIdle()
        {
            if (Bootstrap.Instance == null) SceneManager_LoadBoot();
            else Assert.IsTrue(SceneLoader.Load(SceneId.Hub));
            yield return WaitForScene(SceneId.Hub.ToString());
            CoopLaunchIntent.Begin(null);
            RunLauncher.Begin(Bootstrap.Balance, CoopRulesSeed);
            Assert.IsTrue(SceneLoader.Load(SceneId.CoopGame));
            yield return WaitForScene(SceneId.CoopGame.ToString());
            yield return null;
            var boot = Object.FindObjectOfType<CoopGameBootstrap>();
            Assert.IsNotNull(boot);
            boot.UseInputSource(new ScriptedPointerSource()); // không ai chạm → không ai phóng
            var director = Object.FindObjectOfType<RunDirector>();
            yield return WaitUntil(() => director.Stage != null && !director.Transitioning, "ải đầu Co-op chưa sẵn sàng.");
            yield return new WaitForSeconds(1f); // chờ tiếp đất đầu ải (sự kiện đáp xong)
        }

        private static void SceneManager_LoadBoot() => UnityEngine.SceneManagement.SceneManager.LoadScene(SceneId.Boot.ToString());

        [UnityTest, Timeout(300000)]
        public IEnumerator CoopRules_PerPlayerScoreAndCombo_SoloEventsStillFire()
        {
            Time.captureFramerate = TutorialFlowPlayTests.BotFrameRate;
            try
            {
                yield return EnterCoopIdle();
                var session = Object.FindObjectOfType<StageSession>();
                Assert.AreEqual(2, session.PlayerCount);

                var soloFruit = 0;
                void OnSoloFruit(FruitType t, Vector3 p) => soloFruit++;
                GameEvents.FruitCollected += OnSoloFruit;
                var s0 = session.ScoreOf(0).Total;
                var s1 = session.ScoreOf(1).Total;
                GameEvents.RaiseFruitCollected(1, FruitType.Grape, Vector3.zero);
                GameEvents.RaiseFruitCollected(1, FruitType.Grape, Vector3.zero);
                GameEvents.RaiseFruitCollected(0, FruitType.Grape, Vector3.zero);
                GameEvents.FruitCollected -= OnSoloFruit;

                Assert.AreEqual(3, soloFruit, "Event Solo cũ FruitCollected phải vẫn bắn cho mọi người.");
                var gain0 = session.ScoreOf(0).Total - s0;
                var gain1 = session.ScoreOf(1).Total - s1;
                Assert.Greater(gain0, 0d, "P1 ăn quả mà điểm P1 không tăng.");
                Assert.AreEqual(gain0 * 2d, gain1, 1e-6, "P2 ăn 2 quả phải có điểm gấp đôi P1 ăn 1 quả (điểm riêng từng người).");

                GameEvents.RaiseEnemyKilled(1, Vector3.zero);
                Assert.Greater(session.ScoreOf(1).Total, s1 + gain1, "P2 đạp quái không cộng điểm cho P2.");

                GameEvents.RaisePlayerLaunchedIndexed(1, true);
                GameEvents.RaisePlayerLaunchedIndexed(1, false);
                Assert.AreEqual(0, session.ComboOf(0).Count, "Combo P1 bị đổi khi P2 phóng.");
                Assert.Greater(session.ComboOf(1).Count, 0, "P2 phóng mà combo P2 không tăng.");
                GameEvents.RaisePlayerLandedIndexed(0);
                Assert.Greater(session.ComboOf(1).Count, 0, "P1 đáp làm mất combo của P2.");
                GameEvents.RaisePlayerLandedIndexed(1);
                Assert.AreEqual(0, session.ComboOf(1).Count, "P2 đáp phải ngắt combo P2.");
                AssertNoErrors();
            }
            finally
            {
                Time.captureFramerate = 0;
                TimeScaleService.SlowMoAllowed = true;
            }
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator CoopRules_TeamScoreRewardsRescues_BuffsForTeam_NoLeaderboard_AchievementsCount()
        {
            var save = CleanRecordSave();
            Time.captureFramerate = TutorialFlowPlayTests.BotFrameRate;
            try
            {
                yield return EnterCoopIdle();
                var boot = Object.FindObjectOfType<CoopGameBootstrap>();
                var session = Object.FindObjectOfType<StageSession>();
                var director = Object.FindObjectOfType<RunDirector>();
                var flow = Object.FindObjectOfType<GameFlowController>();
                var p1 = boot.Roster.Players[0];
                var p2 = boot.Roster.Players[1];
                Assert.AreEqual(Poinpy.Run.BuffMode.Coop, director.BuffMode, "Co-op phải rút thẻ từ pool Co-op (có RopeRange).");
                Assert.IsFalse(flow.RecordsLeaderboard);

                // Điểm đội = tổng điểm riêng × (1 + 0.1 × cứu): 2 lần cứu → ×1.2 (RescueTracker → CoopTeamScoring).
                GameEvents.RaiseFruitCollected(0, FruitType.Grape, Vector3.zero);
                GameEvents.RaiseFruitCollected(1, FruitType.Grape, Vector3.zero);
                boot.Scoring.AddRescue();
                boot.Scoring.AddRescue();
                var sum = session.ScoreOf(0).Total + session.ScoreOf(1).Total;
                Assert.AreEqual(sum * 1.2d, session.StageScoreTotal, 1e-3, "Điểm đội ≠ tổng 2 người × 1.2 (2 lần cứu).");
                Assert.AreEqual(2, flow.RunRescues, "Số lần cứu phải đi vào kết quả run.");
                for (var i = 0; i < 5; i++) GameEvents.RaiseCoinCollected(i % 2, Vector3.zero); // coin nhặt cả đội

                // Buff áp CẢ đội + RopeRange vào dây (Q8): thêm trực tiếp rồi chọn thẻ ở Portal để chạy đủ đường sự kiện.
                Assert.IsTrue(director.Run.Buffs.Add(BuffEffect.ExtraLaunch));
                Assert.IsTrue(director.Run.Buffs.Add(BuffEffect.RopeRange));
                var coinsBefore = save.Data.coins;
                var stages = director.Run.StageCount;
                for (var i = 1; i <= stages; i++)
                {
                    GameEvents.RaisePortalReached();
                    if (i < stages)
                    {
                        yield return PickBuff();
                        var expected = i;
                        yield return WaitUntil(() => !director.Transitioning && director.Run.StageIndex == expected, $"chưa sang ải {expected}.");
                        yield return null;
                        if (i == 1)
                        {
                            Assert.Greater(boot.Rope.RangeBonus, 0f, "RopeRange không áp vào dây.");
                            Assert.AreEqual(p1.Launcher.Charges.Max, p2.Launcher.Charges.Max, "Buff lượt phóng không áp cho cả đội.");
                            Assert.AreEqual(p1.Launcher.MaxLaunchHeightBonus, p2.Launcher.MaxLaunchHeightBonus, 1e-5f, "Buff độ cao không áp cho cả đội.");
                        }
                    }
                    else yield return WaitUntil(() => director.Run.Finished, "run chưa kết thúc sau Portal cuối.");
                }

                Assert.IsTrue(director.Run.Won);
                yield return WaitUntil(() => flow.State == GameFlowState.RunComplete, "chưa RunComplete.");
                Assert.IsTrue(flow.Rewards.Settled, "Coin đội chưa được chốt.");
                Assert.Greater(flow.Rewards.CoinsAwarded, 0, "Chốt coin theo điểm đội phải > 0 (nhặt 5 coin).");
                Assert.AreEqual(coinsBefore + flow.Rewards.CoinsAwarded, save.Data.coins, "Coin phải vào save máy đúng một lần.");
                Assert.AreEqual(0, save.Data.leaderboard.Count, "Co-op không được ghi Xếp hạng (Q14).");
                Assert.AreEqual(1, save.Data.stats.runsPlayed, "Chỉ số/thành tựu của chủ máy vẫn phải tính run Co-op.");
                AssertNoErrors();
            }
            finally
            {
                Time.captureFramerate = 0;
                TimeScaleService.SlowMoAllowed = true;
            }
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator CoopRules_BossAim_AlternatesP1P2_AndTintsWarning()
        {
            Time.captureFramerate = TutorialFlowPlayTests.BotFrameRate;
            try
            {
                yield return EnterCoopIdle();
                var boot = Object.FindObjectOfType<CoopGameBootstrap>();
                var aim = new CoopBossAim(boot.Roster);
                Assert.IsTrue(aim.AnyAlive);
                var first = aim.PickTarget();
                var second = aim.PickTarget();
                Assert.AreSame(boot.Roster.Players[0].Life, first, "Skill đầu phải nhắm P1.");
                Assert.AreSame(boot.Roster.Players[1].Life, second, "Skill sau phải nhắm P2.");
                Assert.AreSame(boot.Roster.Players[0].Life, aim.PickTarget(), "Luân phiên quay lại P1.");
                Assert.AreEqual(CoopZoneOverlay.P1Color, aim.TintFor(first));
                Assert.AreEqual(CoopZoneOverlay.P2Color, aim.TintFor(second));

                // Ải Boss thật: director truyền luật nhắm cho boss, boss đổi mục tiêu mỗi lần báo hiệu skill.
                var director = Object.FindObjectOfType<RunDirector>();
                Assert.IsInstanceOf<CoopBossAim>(director.BossAim);
                var stages = director.Run.StageCount;
                for (var i = 1; i < stages; i++)
                {
                    GameEvents.RaisePortalReached();
                    yield return PickBuff();
                    var expected = i;
                    yield return WaitUntil(() => !director.Transitioning && director.Run.StageIndex == expected, $"chưa sang ải {expected}.");
                    yield return null;
                }
                var boss = Object.FindObjectOfType<BossController>();
                if (boss == null) { Assert.Inconclusive("Ải cuối của biome này không có boss (chưa có prefab) – chỉ kiểm được luật nhắm thuần ở trên."); yield break; }
                Assert.IsInstanceOf<CoopBossAim>(boss.Aim, "Boss không nhận luật nhắm của đội.");
                foreach (var p in boot.Roster.Players) p.Life.SetInvulnerable(120f); // không để đòn boss kết thúc test sớm

                var seen = new System.Collections.Generic.HashSet<PlayerLife>();
                var deadline = Time.realtimeSinceStartup + 90f;
                var lastPhase = BossPhase.Idle;
                while (Time.realtimeSinceStartup < deadline && seen.Count < 2)
                {
                    var phase = boss.Brain.Phase;
                    if (phase == BossPhase.Telegraph && lastPhase != BossPhase.Telegraph) seen.Add(boss.Target);
                    lastPhase = phase;
                    yield return null;
                }
                Assert.AreEqual(2, seen.Count, "Boss không nhắm cả P1 lẫn P2 sau nhiều skill (luân phiên hỏng?).");
                AssertNoErrors();
            }
            finally
            {
                Time.captureFramerate = 0;
                TimeScaleService.SlowMoAllowed = true;
            }
        }
    }
}
