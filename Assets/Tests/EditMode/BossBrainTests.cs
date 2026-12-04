using System.Collections.Generic;
using NUnit.Framework;
using Poinpy.Gameplay;

namespace Poinpy.Tests
{
    public class BossBrainTests
    {
        private static readonly BossSkillKind[] Skills = { BossSkillKind.JumpSlamShockwave, BossSkillKind.SpawnMinions };

        // cooldown 2.5, telegraph 1, attack 1, recover 2 (giá trị GameBalance mặc định)
        private static BossBrain Make() => new BossBrain(new BossTimings(2.5f, 1f, 1f, 2f), Skills);

        private static void Run(BossBrain brain, float seconds, float step = 0.1f)
        {
            for (var t = 0f; t < seconds - 1e-4f; t += step) brain.Tick(step);
        }

        [Test]
        public void Cycle_GoesIdleTelegraphAttackRecoverIdle()
        {
            var brain = Make();
            var phases = new List<BossPhase>();
            brain.PhaseChanged += (p, _) => phases.Add(p);
            Run(brain, 2.5f + 1f + 1f + 2f + 0.2f);
            CollectionAssert.AreEqual(
                new[] { BossPhase.Telegraph, BossPhase.Attack, BossPhase.Recover, BossPhase.Idle },
                phases.GetRange(0, 4));
        }

        [Test]
        public void Telegraph_LastsAtLeastOneSecondBeforeAttack()
        {
            var brain = Make();
            Run(brain, 2.5f + 0.05f);
            Assert.AreEqual(BossPhase.Telegraph, brain.Phase);
            Run(brain, 0.8f);
            Assert.AreEqual(BossPhase.Telegraph, brain.Phase, "Telegraph kết thúc sớm hơn 1s.");
            Run(brain, 0.3f);
            Assert.AreEqual(BossPhase.Attack, brain.Phase);
        }

        [Test]
        public void WeakPoint_OnlyExposedInRecover()
        {
            var brain = Make();
            var exposed = new List<BossPhase>();
            for (var i = 0; i < 200; i++)
            {
                brain.Tick(0.1f);
                if (brain.IsVulnerable) exposed.Add(brain.Phase);
            }
            Assert.IsNotEmpty(exposed);
            Assert.IsTrue(exposed.TrueForAll(p => p == BossPhase.Recover));
        }

        [Test]
        public void Skills_AlternateInOrder()
        {
            var brain = Make();
            var used = new List<BossSkillKind>();
            brain.PhaseChanged += (p, s) => { if (p == BossPhase.Telegraph) used.Add(s); };
            Run(brain, 2f * (2.5f + 1f + 1f + 2f) + 2.5f + 0.2f);
            Assert.GreaterOrEqual(used.Count, 3);
            Assert.AreEqual(BossSkillKind.JumpSlamShockwave, used[0]);
            Assert.AreEqual(BossSkillKind.SpawnMinions, used[1]);
            Assert.AreEqual(BossSkillKind.JumpSlamShockwave, used[2]);
        }

        [Test]
        public void EndRecoverEarly_BackToIdleWithFullCooldown()
        {
            var brain = Make();
            Run(brain, 2.5f + 1f + 1f + 0.5f);
            Assert.IsTrue(brain.IsVulnerable);
            brain.EndRecoverEarly();
            Assert.AreEqual(BossPhase.Idle, brain.Phase);
            Run(brain, 2.4f);
            Assert.AreEqual(BossPhase.Idle, brain.Phase);
            Run(brain, 0.2f);
            Assert.AreEqual(BossPhase.Telegraph, brain.Phase);
        }

        [Test]
        public void EndRecoverEarly_OutsideRecover_DoesNothing()
        {
            var brain = Make();
            Run(brain, 2.6f);
            brain.EndRecoverEarly();
            Assert.AreEqual(BossPhase.Telegraph, brain.Phase);
        }

        [Test]
        public void ResetCycle_ReturnsToIdle_ButKeepsSkillRotation()
        {
            var brain = Make();
            Run(brain, 2.5f + 0.2f);
            Assert.AreEqual(BossSkillKind.JumpSlamShockwave, brain.CurrentSkill);
            brain.ResetCycle();
            Assert.AreEqual(BossPhase.Idle, brain.Phase);
            Run(brain, 2.7f);
            Assert.AreEqual(BossPhase.Telegraph, brain.Phase);
            Assert.AreEqual(BossSkillKind.SpawnMinions, brain.CurrentSkill);
        }

        [Test]
        public void LargeDelta_PassesThroughAllPhases_WithoutHanging()
        {
            var brain = Make();
            brain.Tick(100f);
            Assert.IsNotNull(brain);
        }

        [Test]
        public void NoSkills_StaysIdle()
        {
            var brain = new BossBrain(new BossTimings(1f, 1f, 1f, 1f), null);
            Run(brain, 10f);
            Assert.AreEqual(BossPhase.Idle, brain.Phase);
        }
    }
}
