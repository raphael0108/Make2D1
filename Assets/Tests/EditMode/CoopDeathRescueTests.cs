using NUnit.Framework;
using Poinpy.Coop;

namespace Poinpy.Tests
{
    /// <summary>Gục/hồi/thua đội + đếm cứu bạn (PHASE5_PLAN Q4, Q7, GDD §10 #75).</summary>
    public class CoopDeathRescueTests
    {
        private const float Dt = 0.1f;

        private static CoopDeathSample None => default;
        private static CoopDeathSample Hit => new CoopDeathSample { HazardHit = true };
        private static CoopDeathSample Fell => new CoopDeathSample { BelowFallLine = true };
        private static CoopDeathSample FellHeld => new CoopDeathSample { BelowFallLine = true, Held = true };

        private static CoopDeathPolicy Policy(bool bothDown = true) => new CoopDeathPolicy(3f, 2f, bothDown);

        [Test]
        public void HazardHit_DownsOnePlayer_TeamKeepsPlaying()
        {
            var p = Policy();
            var tick = p.Tick(Dt, Hit, None);
            Assert.AreEqual(1, tick.NewlyDownedMask);
            Assert.IsFalse(tick.TeamLost);
            Assert.IsTrue(p.IsDown(0));
            Assert.IsFalse(p.IsDown(1));
            Assert.AreEqual(CoopDownCause.Hazard, p.CauseOf(0));
        }

        [Test]
        public void DownedPlayer_RespawnsAfterDownedSeconds_WithInvulnerability()
        {
            var p = Policy();
            p.Tick(Dt, Hit, None);
            CoopDeathTick tick = default;
            var elapsed = 0f;
            while (p.IsDown(0) && elapsed < 5f)
            {
                tick = p.Tick(Dt, None, None);
                elapsed += Dt;
            }
            Assert.AreEqual(3f, elapsed, 0.15f);
            Assert.AreEqual(1, tick.RespawnedMask);
            Assert.IsTrue(p.IsInvulnerable(0));
            Assert.AreEqual(CoopDownCause.None, p.CauseOf(0));
        }

        [Test]
        public void Invulnerable_IgnoresHazard_ButNotFall_AndExpires()
        {
            var p = Policy();
            p.Tick(Dt, Hit, None);
            while (p.IsDown(0)) p.Tick(Dt, None, None);

            var tick = p.Tick(Dt, Hit, None);
            Assert.AreEqual(0, tick.NewlyDownedMask, "bất tử chặn bẫy/quái");

            for (var i = 0; i < 30; i++) p.Tick(Dt, None, None);
            Assert.IsFalse(p.IsInvulnerable(0));
            Assert.AreEqual(1, p.Tick(Dt, Hit, None).NewlyDownedMask, "hết bất tử lại chết bình thường");
        }

        [Test]
        public void Invulnerable_StillFallsBelowLine()
        {
            var p = Policy();
            p.Tick(Dt, Hit, None);
            while (p.IsDown(0)) p.Tick(Dt, None, None);
            Assert.IsTrue(p.IsInvulnerable(0));
            Assert.AreEqual(1, p.Tick(Dt, Fell, None).NewlyDownedMask);
            Assert.AreEqual(CoopDownCause.Fall, p.CauseOf(0));
        }

        [Test]
        public void FallBelowLine_HeldByRope_DoesNotDown()
        {
            var p = Policy();
            var tick = p.Tick(Dt, FellHeld, None);
            Assert.AreEqual(0, tick.NewlyDownedMask);
            Assert.IsFalse(p.IsDown(0));
        }

        [Test]
        public void FallBelowLine_NotHeld_Downs()
        {
            var p = Policy();
            Assert.AreEqual(2, p.Tick(Dt, None, Fell).NewlyDownedMask);
            Assert.AreEqual(CoopDownCause.Fall, p.CauseOf(1));
        }

        [Test]
        public void BothDownTogether_TeamLost_AndLatched()
        {
            var p = Policy();
            var tick = p.Tick(Dt, Hit, Fell);
            Assert.IsTrue(tick.TeamLost);
            Assert.IsTrue(p.TeamLost);
            Assert.IsTrue(p.Tick(Dt, None, None).TeamLost, "thua được giữ tới khi hồi sinh đội");
        }

        [Test]
        public void SecondPlayerDownsWhileFirstStillDown_TeamLost()
        {
            var p = Policy();
            p.Tick(Dt, Hit, None);
            for (var i = 0; i < 10; i++) Assert.IsFalse(p.Tick(Dt, None, None).TeamLost);
            Assert.IsTrue(p.Tick(Dt, None, Hit).TeamLost);
        }

        [Test]
        public void SecondPlayerDowns_AfterFirstRespawned_NoLoss()
        {
            var p = Policy();
            p.Tick(Dt, Hit, None);
            while (p.IsDown(0)) p.Tick(Dt, None, None);
            Assert.IsFalse(p.Tick(Dt, None, Hit).TeamLost);
        }

        [Test]
        public void LoseOnlyWhenBothFallFalse_AnyDownLosesTeam()
        {
            var p = Policy(bothDown: false);
            Assert.IsTrue(p.Tick(Dt, Hit, None).TeamLost);
        }

        [Test]
        public void ResetForRevive_BringsBothBack_WithInvulnerability()
        {
            var p = Policy();
            p.Tick(Dt, Hit, Fell);
            p.ResetForRevive();
            Assert.IsFalse(p.TeamLost);
            Assert.IsFalse(p.IsDown(0));
            Assert.IsFalse(p.IsDown(1));
            Assert.IsTrue(p.IsInvulnerable(0));
            Assert.IsTrue(p.IsInvulnerable(1));
            Assert.AreEqual(0, p.Tick(Dt, Hit, Hit).NewlyDownedMask, "bất tử sau hồi sinh đội");
        }

        // ---------------- RescueTracker ----------------

        private static RescueSample Hanging(bool below = true) =>
            new RescueSample { Hanging = true, BelowFallLine = below };

        private static RescueSample Landed => new RescueSample { Grounded = true };

        [Test]
        public void Rescue_HangingBelowFallLine_ThenLand_CountsOnce()
        {
            var t = new RescueTracker();
            Assert.IsFalse(t.Update(1, Hanging()));
            Assert.IsTrue(t.IsArmed(1));
            Assert.IsTrue(t.Update(1, Landed));
            Assert.AreEqual(1, t.Rescues);
            Assert.IsFalse(t.Update(1, Landed), "đáp tiếp không tính lần nữa");
            Assert.AreEqual(1, t.Rescues);
        }

        [Test]
        public void Rescue_HangingAboveFallLine_DoesNotCount()
        {
            var t = new RescueTracker();
            t.Update(0, Hanging(below: false));
            Assert.IsFalse(t.Update(0, Landed));
            Assert.AreEqual(0, t.Rescues);
        }

        [Test]
        public void Rescue_OutOfLaunchesAndFalling_ArmsEvenAboveFallLine()
        {
            var t = new RescueTracker();
            t.Update(0, new RescueSample { Hanging = true, OutOfLaunches = true, Falling = true });
            Assert.IsTrue(t.Update(0, Landed));
        }

        [Test]
        public void Rescue_OutOfLaunchesButRising_DoesNotArm()
        {
            var t = new RescueTracker();
            t.Update(0, new RescueSample { Hanging = true, OutOfLaunches = true, Falling = false });
            Assert.IsFalse(t.IsArmed(0));
        }

        [Test]
        public void Rescue_NotHangingBelowFallLine_DoesNotArm()
        {
            var t = new RescueTracker();
            t.Update(0, new RescueSample { Hanging = false, BelowFallLine = true });
            Assert.IsFalse(t.IsArmed(0));
        }

        [Test]
        public void Rescue_DownedClearsArmed_NoCreditOnLaterLanding()
        {
            var t = new RescueTracker();
            t.Update(0, Hanging());
            t.Update(0, new RescueSample { Downed = true });
            Assert.IsFalse(t.Update(0, Landed));
            Assert.AreEqual(0, t.Rescues);
        }

        [Test]
        public void Rescue_PlayersTrackedIndependently_AndClearArmedKeepsCount()
        {
            var t = new RescueTracker();
            t.Update(0, Hanging());
            t.Update(1, Landed);
            Assert.IsTrue(t.IsArmed(0));
            Assert.IsFalse(t.IsArmed(1));
            t.Update(0, Landed);
            t.Update(1, Hanging());
            t.ClearArmed();
            Assert.AreEqual(1, t.Rescues);
            Assert.IsFalse(t.Update(1, Landed));
            t.Reset();
            Assert.AreEqual(0, t.Rescues);
        }
    }
}
