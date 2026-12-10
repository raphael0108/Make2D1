using NUnit.Framework;
using Poinpy.Coop;
using Poinpy.Core;
using Poinpy.Meta;
using UnityEngine;

namespace Poinpy.Tests
{
    /// <summary>5d: bố cục màn ngang, toán camera nhóm, intent Hub→CoopGame, chọn skin P2.</summary>
    public class Coop5dLayoutTests
    {
        [Test]
        public void Zones_SplitScreenInHalf()
        {
            var z = CoopLayout.Zones(1920f, 1080f);
            Assert.AreEqual(new Rect(0, 0, 960, 1080), z[0]);
            Assert.AreEqual(new Rect(960, 0, 960, 1080), z[1]);
        }

        [Test]
        public void Zones_BotPlayer2_FullScreenForP1_EmptyForP2()
        {
            var z = CoopLayout.Zones(1920f, 1080f, true);
            Assert.IsTrue(z[0].Contains(new Vector2(1500f, 300f)));
            Assert.IsFalse(z[1].Contains(new Vector2(1500f, 300f)));
            Assert.IsFalse(z[1].Contains(Vector2.zero));
        }

        [TestCase(1920f, 1080f)]
        [TestCase(2340f, 1080f)]
        [TestCase(2400f, 1080f)]
        public void SideBands_LandscapeLeavesBandsEitherSideOfColumn(float w, float h)
        {
            const float level = 12f;
            const float ortho = 6f;
            var column = CoopLayout.ColumnPixelWidth(w, h, level, ortho);
            Assert.Less(column, w);
            var bands = CoopLayout.SideBands(w, h, level, ortho);
            Assert.AreEqual((w - column) * 0.5f, bands[0].width, 0.01f);
            Assert.AreEqual(bands[0].width, bands[1].width, 0.01f);
            Assert.AreEqual(w, bands[0].width + column + bands[1].width, 0.01f);
            Assert.AreEqual(w, bands[1].xMax, 0.01f);
        }

        [Test]
        public void SideBands_PortraitWindowHasNoBands()
        {
            var bands = CoopLayout.SideBands(1080f, 1920f, 12f, 12f / (2f * 1080f / 1920f)); // ortho vừa khít bề rộng cột
            Assert.AreEqual(0f, bands[0].width, 0.01f);
            Assert.AreEqual(0f, bands[1].width, 0.01f);
        }

        [Test]
        public void OrthoSize_ClampedToZoomMinMax()
        {
            const float aspect = 16f / 9f; // cột 12u chỉ cần ortho ≈ 3.4 nên zoomMin/Max quyết định
            Assert.AreEqual(6f, CoopCameraMath.OrthoSize(0f, 0f, 0f, 3f, 6f, 10f, 4f, 12f, 0f, aspect), 0.001f);
            Assert.AreEqual(8f, CoopCameraMath.OrthoSize(0f, 5f, -5f, 3f, 6f, 10f, 4f, 12f, 0f, aspect), 0.001f);
            Assert.AreEqual(10f, CoopCameraMath.OrthoSize(0f, 20f, -20f, 3f, 6f, 10f, 4f, 12f, 0f, aspect), 0.001f);
        }

        [Test]
        public void OrthoSize_ZoomMaxNeverBelowRopeNeeds()
        {
            // dây tối đa 30 + lề 3 → nửa = 16.5 > zoomMax 10
            Assert.AreEqual(16.5f, CoopCameraMath.OrthoSize(0f, 20f, -20f, 3f, 6f, 10f, 30f, 12f, 0f, 16f / 9f), 0.001f);
        }

        [Test]
        public void OrthoSize_PortraitWindowKeepsWholeColumnVisible()
        {
            var size = CoopCameraMath.OrthoSize(0f, 0f, 0f, 3f, 6f, 10f, 4f, 12f, 0f, 9f / 16f);
            Assert.AreEqual(6f / (9f / 16f), size, 0.001f); // bề rộng cột chơi thắng zoomMax
        }

        [Test]
        public void FocusY_IsMidpoint() => Assert.AreEqual(4f, CoopCameraMath.FocusY(2f, 6f), 0.0001f);

        [Test]
        public void GroupFallLine_IsBelowCameraBottomByMargin() => Assert.AreEqual(-3f, CoopCameraMath.GroupFallLineY(5f, 7f, 1f), 0.0001f);

        [Test]
        public void LaunchIntent_TracksModeAndPickedSkin()
        {
            CoopLaunchIntent.Clear();
            Assert.AreEqual(SceneId.Game, CoopLaunchIntent.RunScene);
            CoopLaunchIntent.Begin("skin_x");
            Assert.IsTrue(CoopLaunchIntent.Active);
            Assert.AreEqual("skin_x", CoopLaunchIntent.P2SkinId);
            Assert.AreEqual(SceneId.CoopGame, CoopLaunchIntent.RunScene);
            CoopLaunchIntent.Clear();
            Assert.IsFalse(CoopLaunchIntent.Active);
            Assert.IsNull(CoopLaunchIntent.P2SkinId);
        }

        [Test]
        public void SkinCycler_WrapsBothWaysAndHandlesUnknown()
        {
            var owned = new[] { "a", "b", "c" };
            Assert.AreEqual("b", SkinCycler.Step(owned, "a", 1));
            Assert.AreEqual("a", SkinCycler.Step(owned, "c", 1));
            Assert.AreEqual("c", SkinCycler.Step(owned, "a", -1));
            Assert.AreEqual("a", SkinCycler.Step(owned, "zzz", 1));
            Assert.AreEqual("a", SkinCycler.Step(owned, null, -1));
            Assert.IsNull(SkinCycler.Step(new string[0], "a", 1));
            Assert.IsNull(SkinCycler.Step(null, "a", 1));
        }
    }
}
