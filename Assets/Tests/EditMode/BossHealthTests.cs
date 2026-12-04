using NUnit.Framework;
using Poinpy.Gameplay;

namespace Poinpy.Tests
{
    public class BossHealthTests
    {
        [Test]
        public void ThreeHits_DefeatBoss()
        {
            var health = new BossHealth(3, 1f);
            Assert.IsTrue(health.TryHit(0f));
            Assert.IsTrue(health.TryHit(2f));
            Assert.AreEqual(1, health.Remaining);
            Assert.IsFalse(health.IsDefeated);
            Assert.IsTrue(health.TryHit(4f));
            Assert.IsTrue(health.IsDefeated);
            Assert.AreEqual(0, health.Remaining);
        }

        [Test]
        public void HitDuringInvulnerability_IsIgnored()
        {
            var health = new BossHealth(3, 1f);
            Assert.IsTrue(health.TryHit(0f));
            Assert.IsFalse(health.TryHit(0.5f));
            Assert.AreEqual(2, health.Remaining);
            Assert.IsTrue(health.TryHit(1f));
            Assert.AreEqual(1, health.Remaining);
        }

        [Test]
        public void AfterDefeat_NoMoreHits()
        {
            var health = new BossHealth(1, 0f);
            Assert.IsTrue(health.TryHit(0f));
            Assert.IsFalse(health.TryHit(10f));
            Assert.AreEqual(0, health.Remaining);
        }

        [Test]
        public void Constructor_ClampsRequiredToAtLeastOne()
        {
            var health = new BossHealth(0, -1f);
            Assert.AreEqual(1, health.Required);
        }
    }
}
