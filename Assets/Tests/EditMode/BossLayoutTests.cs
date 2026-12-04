using NUnit.Framework;
using Poinpy.Gameplay;

namespace Poinpy.Tests
{
    public class BossLayoutTests
    {
        [Test]
        public void Width_IsRatioOfLevelWidth()
        {
            Assert.AreEqual(6.6f, BossLayout.Width(12f, 0.55f), 1e-4f);
            Assert.AreEqual(2.2f, BossLayout.Scale(3f, 6.6f), 1e-4f);
        }

        [Test]
        public void AnchorY_TopOfBossSitsRightBelowHudRow()
        {
            const float view = 22f, hud = 0.12f, bossH = 5f, camY = 100f;
            var y = BossLayout.AnchorY(camY, view, hud, bossH);
            var bossTop = y + bossH * 0.5f;
            Assert.AreEqual(camY + view * 0.5f - view * hud, bossTop, 1e-4f);
        }

        [Test]
        public void TopAbovePortal_LeavesRoomForHudBossAndClearance()
        {
            Assert.AreEqual(22f * 0.12f + 5f + 4f, BossLayout.TopAbovePortal(22f, 0.12f, 5f, 4f), 1e-4f);
        }

        [Test]
        public void BossBottomAtStageTop_StaysAbovePortalByClearance()
        {
            const float view = 22f, hud = 0.12f, bossH = 5f, clearance = 4f, portalY = 150f;
            var top = portalY + BossLayout.TopAbovePortal(view, hud, bossH, clearance);
            var camY = top - view * 0.5f;
            var bossBottom = BossLayout.AnchorY(camY, view, hud, bossH) - bossH * 0.5f;
            Assert.AreEqual(portalY + clearance, bossBottom, 1e-3f);
        }

        [Test]
        public void SwayX_StaysInsideWalls()
        {
            const float level = 12f, width = 6.6f;
            for (var t = 0f; t < 60f; t += 0.1f)
            {
                var x = BossLayout.SwayX(0f, level, width, 0.8f, 0.6f, t);
                Assert.LessOrEqual(System.Math.Abs(x) + width * 0.5f, level * 0.5f, $"t={t}");
            }
        }

        [Test]
        public void SwayX_NoRange_StaysCentered()
        {
            Assert.AreEqual(3f, BossLayout.SwayX(3f, 12f, 6.6f, 0f, 1f, 1.7f), 1e-5f);
        }

        [Test]
        public void ScaleCount_GrowsWithProgressAndRespectsCap()
        {
            Assert.AreEqual(2, BossLayout.Scale(2, 0f, 0.5f, 4));
            Assert.AreEqual(3, BossLayout.Scale(2, 1f, 0.5f, 4));
            Assert.AreEqual(1, BossLayout.Scale(1, 0.2f, 0.5f, 3));
            Assert.AreEqual(2, BossLayout.Scale(1, 1f, 0.5f, 3));
            Assert.AreEqual(3, BossLayout.Scale(2, 1f, 5f, 3), "chặn trần");
            Assert.AreEqual(2, BossLayout.Scale(2, 9f, 0f, 4), "bonus 0 = không đổi, progress bị kẹp");
        }
    }
}
