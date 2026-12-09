using NUnit.Framework;
using Poinpy.Coop;
using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Tests
{
    /// <summary>Luật dây Co-op thuần (PHASE5_PLAN §3.3, Q5/Q6/Q8) + số liệu GameBalance nhất quán.</summary>
    public class CoopRopeTests
    {
        [Test]
        public void EffectiveMaxLength_ScalesWithRangeBonus()
        {
            Assert.AreEqual(4f, RopeRules.EffectiveMaxLength(4f, 0f), 1e-5f);
            Assert.AreEqual(4.8f, RopeRules.EffectiveMaxLength(4f, 0.2f), 1e-5f);
            Assert.AreEqual(6.4f, RopeRules.EffectiveMaxLength(4f, 0.6f), 1e-5f);
            Assert.AreEqual(4f, RopeRules.EffectiveMaxLength(4f, -1f), 1e-5f, "bonus âm bị bỏ qua");
        }

        [Test]
        public void EffectiveSlackLength_ScalesAndNeverExceedsMax()
        {
            Assert.AreEqual(3.5f, RopeRules.EffectiveSlackLength(3.5f, 4f, 0f), 1e-5f);
            Assert.AreEqual(4.2f, RopeRules.EffectiveSlackLength(3.5f, 4f, 0.2f), 1e-5f);
            Assert.AreEqual(4f, RopeRules.EffectiveSlackLength(5f, 4f, 0f), 1e-5f, "chùng không vượt tối đa");
        }

        [Test]
        public void Tension_TautOnlyBeyondSlackLength()
        {
            Assert.AreEqual(RopeTension.Slack, RopeRules.TensionAt(3.5f, 3.5f));
            Assert.AreEqual(RopeTension.Taut, RopeRules.TensionAt(3.51f, 3.5f));
        }

        [Test]
        public void SpringForce_ZeroWhenSlack_GrowsWithStretch()
        {
            Assert.AreEqual(0f, RopeRules.SpringForce(3f, 3.5f, 40f, 4f, 5f), 1e-5f);
            var small = RopeRules.SpringForce(3.6f, 3.5f, 40f, 4f, 0f);
            var big = RopeRules.SpringForce(3.9f, 3.5f, 40f, 4f, 0f);
            Assert.AreEqual(4f, small, 1e-4f);
            Assert.Greater(big, small);
        }

        [Test]
        public void SpringForce_DampingOnlyResistsSeparation_NeverPushes()
        {
            var still = RopeRules.SpringForce(3.6f, 3.5f, 40f, 4f, 0f);
            var separating = RopeRules.SpringForce(3.6f, 3.5f, 40f, 4f, 2f);
            var approaching = RopeRules.SpringForce(3.6f, 3.5f, 40f, 4f, -50f);
            Assert.AreEqual(still + 8f, separating, 1e-4f);
            Assert.AreEqual(still, approaching, 1e-4f, "đang lại gần không giảm lực lò xo");
            Assert.GreaterOrEqual(approaching, 0f);
        }

        [Test]
        public void ShouldReel_NeedsAnchorGroundedOtherHangingTautAndDelay()
        {
            Assert.IsTrue(RopeRules.ShouldReel(true, false, RopeTension.Taut, 0.4f, 0.4f));
            Assert.IsFalse(RopeRules.ShouldReel(true, false, RopeTension.Taut, 0.39f, 0.4f), "chưa đủ độ trễ");
            Assert.IsFalse(RopeRules.ShouldReel(true, false, RopeTension.Slack, 1f, 0.4f), "dây chùng");
            Assert.IsFalse(RopeRules.ShouldReel(false, false, RopeTension.Taut, 1f, 0.4f), "không ai neo");
            Assert.IsFalse(RopeRules.ShouldReel(true, true, RopeTension.Taut, 1f, 0.4f), "cả hai đứng đất");
        }

        [Test]
        public void ReelLength_ShrinksByVelocityAndClampsToMin()
        {
            Assert.AreEqual(3.5f, RopeRules.ReelLength(4f, 3f, 1f / 6f, 1f), 1e-5f);
            Assert.AreEqual(1f, RopeRules.ReelLength(1.2f, 3f, 1f, 1f), 1e-5f);
            Assert.AreEqual(4f, RopeRules.ReelLength(4f, 3f, -1f, 1f), 1e-5f, "dt âm không làm dài dây");
        }

        [Test]
        public void IsHeld_PartnerAnchoredAndTaut()
        {
            Assert.IsTrue(RopeRules.IsHeld(true, RopeTension.Taut));
            Assert.IsFalse(RopeRules.IsHeld(true, RopeTension.Slack));
            Assert.IsFalse(RopeRules.IsHeld(false, RopeTension.Taut));
        }

        [Test]
        public void EffectiveMass_AnchorIsHeavier()
        {
            Assert.AreEqual(3f, RopeRules.EffectiveMass(1f, true, 3f), 1e-5f);
            Assert.AreEqual(1f, RopeRules.EffectiveMass(1f, false, 3f), 1e-5f);
            Assert.AreEqual(1f, RopeRules.EffectiveMass(1f, true, 0.2f), 1e-5f, "tỉ lệ < 1 bị nâng về 1");
        }

        [Test]
        public void SagDepth_IsZeroWhenTaut_AndGrowsAsPointsApproach()
        {
            Assert.AreEqual(0f, RopeRules.SagDepth(3.5f, 3.5f), 1e-5f);
            Assert.AreEqual(0f, RopeRules.SagDepth(4f, 3.5f), 1e-5f, "dây đã căng: không võng");
            Assert.AreEqual(1.75f, RopeRules.SagDepth(0f, 3.5f), 1e-5f, "hai điểm trùng: dây gập đôi, võng L/2");
            Assert.Greater(RopeRules.SagDepth(1f, 3.5f), RopeRules.SagDepth(3f, 3.5f));
        }

        [Test]
        public void SagOffset_IsParabola_ZeroAtEnds()
        {
            Assert.AreEqual(0f, RopeRules.SagOffset(0f, 2f), 1e-5f);
            Assert.AreEqual(0f, RopeRules.SagOffset(1f, 2f), 1e-5f);
            Assert.AreEqual(2f, RopeRules.SagOffset(0.5f, 2f), 1e-5f);
            Assert.AreEqual(0f, RopeRules.SagOffset(-1f, 2f), 1e-5f, "t ngoài [0,1] bị kẹp");
        }

        [Test]
        public void Balance_Defaults_AreConsistent()
        {
            var b = ScriptableObject.CreateInstance<GameBalance>();
            try
            {
                Assert.Less(b.coopRopeSlackLength, b.coopRopeMaxLength, "chùng < tối đa");
                Assert.Greater(b.coopRopeReelSpeed, 0f);
                Assert.GreaterOrEqual(b.coopRopeAnchorMassRatio, 1f);
                Assert.Greater(b.coopDownedSeconds, 0f);
                Assert.LessOrEqual(b.coopZoomMin, b.coopZoomMax);

                // Zoom xa nhất phải chứa dây ở trần RopeRange (PHASE5_PLAN §3.4).
                var cappedBonus = b.coopRopeRangeStackCap * b.roguelikeRopeRangeBonus;
                var maxLen = RopeRules.EffectiveMaxLength(b.coopRopeMaxLength, cappedBonus);
                Assert.GreaterOrEqual(b.coopZoomMax, RopeRules.MinZoomMaxForRope(maxLen, b.coopZoomPadding),
                    "coopZoomMax phải chứa dây dài nhất (kể cả RopeRange tới trần)");
            }
            finally
            {
                Object.DestroyImmediate(b);
            }
        }
    }
}
