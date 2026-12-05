using System.Collections.Generic;
using NUnit.Framework;
using Poinpy.Run;

namespace Poinpy.Tests
{
    public class TutorialFlowTests
    {
        private static TutorialSignal S(TutorialSignalKind k, int zone = -1, int value = 0) => new TutorialSignal(k, zone, value);

        private static TutorialStepSpec Spec(TutorialStepId id, bool ordered, float minShow, params TutorialRequirement[] reqs) =>
            new TutorialStepSpec { id = id, ordered = ordered, minShowSeconds = minShow, requirements = reqs };

        private static List<TutorialStepSpec> Two(bool ordered = false, float minShow = 0f) => new List<TutorialStepSpec>
        {
            Spec(TutorialStepId.Launch, ordered, minShow,
                TutorialRequirement.Of(TutorialSignalKind.Launched), TutorialRequirement.Of(TutorialSignalKind.Landed, 1, 7)),
            Spec(TutorialStepId.Fruit, false, minShow, TutorialRequirement.Of(TutorialSignalKind.Confirm)),
        };

        [Test]
        public void SignalsForOtherSteps_AreIgnored()
        {
            var flow = new TutorialFlow(Two());
            flow.Begin();
            flow.Notify(S(TutorialSignalKind.Confirm));
            flow.Notify(S(TutorialSignalKind.Landed, 9));
            Assert.AreEqual(0, flow.Index);
            Assert.AreEqual(0, flow.Progress(1));
        }

        [Test]
        public void AllRequirements_Needed_AnyOrder()
        {
            var flow = new TutorialFlow(Two());
            flow.Begin();
            flow.Notify(S(TutorialSignalKind.Landed, 7));
            Assert.AreEqual(0, flow.Index);
            flow.Notify(S(TutorialSignalKind.Launched));
            Assert.AreEqual(1, flow.Index);
        }

        [Test]
        public void Ordered_RequiresSequence()
        {
            var flow = new TutorialFlow(Two(ordered: true));
            flow.Begin();
            flow.Notify(S(TutorialSignalKind.Landed, 7)); // trước Launched: không tính
            flow.Notify(S(TutorialSignalKind.Launched));
            Assert.AreEqual(0, flow.Index);
            flow.Notify(S(TutorialSignalKind.Landed, 7));
            Assert.AreEqual(1, flow.Index);
        }

        [Test]
        public void ZoneId_MustMatch()
        {
            var flow = new TutorialFlow(Two());
            flow.Begin();
            flow.Notify(S(TutorialSignalKind.Launched));
            flow.Notify(S(TutorialSignalKind.Landed, 6));
            Assert.AreEqual(0, flow.Index);
            flow.Notify(S(TutorialSignalKind.Landed, 7));
            Assert.AreEqual(1, flow.Index);
        }

        [Test]
        public void Count_MustReach()
        {
            var steps = new List<TutorialStepSpec>
            {
                Spec(TutorialStepId.Fruit, false, 0f, TutorialRequirement.Of(TutorialSignalKind.FruitCollected, 3)),
            };
            var flow = new TutorialFlow(steps);
            var finished = 0;
            flow.Finished += _ => finished++;
            flow.Begin();
            flow.Notify(S(TutorialSignalKind.FruitCollected));
            flow.Notify(S(TutorialSignalKind.FruitCollected));
            Assert.AreEqual(2, flow.Progress(0));
            Assert.AreEqual(0, finished);
            flow.Notify(S(TutorialSignalKind.FruitCollected));
            Assert.AreEqual(1, finished);
        }

        [Test]
        public void MinValue_FiltersCombo()
        {
            var steps = new List<TutorialStepSpec>
            {
                Spec(TutorialStepId.Combo, false, 0f, TutorialRequirement.Of(TutorialSignalKind.FruitCollected, 1, -1, 2)),
            };
            var flow = new TutorialFlow(steps);
            flow.Begin();
            flow.Notify(S(TutorialSignalKind.FruitCollected, -1, 1));
            Assert.IsTrue(flow.IsRunning);
            flow.Notify(S(TutorialSignalKind.FruitCollected, -1, 2));
            Assert.IsTrue(flow.IsFinished);
        }

        [Test]
        public void Died_ResetsCounts_ExceptKeepOnReset_AndRaisesStepReset()
        {
            var steps = new List<TutorialStepSpec>
            {
                Spec(TutorialStepId.Fruit, false, 0f,
                    TutorialRequirement.Of(TutorialSignalKind.FruitCollected, 3, keepOnReset: true),
                    TutorialRequirement.Of(TutorialSignalKind.Landed, 2)),
            };
            var flow = new TutorialFlow(steps);
            var resets = 0;
            flow.StepReset += _ => resets++;
            flow.Begin();
            flow.Notify(S(TutorialSignalKind.FruitCollected));
            flow.Notify(S(TutorialSignalKind.Landed));
            flow.Notify(S(TutorialSignalKind.Died));
            Assert.AreEqual(1, resets);
            Assert.AreEqual(1, flow.Progress(0), "quả đã ăn giữ nguyên");
            Assert.AreEqual(0, flow.Progress(1));
            Assert.IsTrue(flow.IsRunning, "chết không kết thúc tutorial");
            Assert.AreEqual(0, flow.Index);
        }

        [Test]
        public void MinShowSeconds_DelaysCompletionUntilTick()
        {
            var flow = new TutorialFlow(Two(minShow: 1f));
            var completed = new List<TutorialStepId>();
            flow.StepCompleted += s => completed.Add(s.id);
            flow.Begin();
            flow.Notify(S(TutorialSignalKind.Launched));
            flow.Notify(S(TutorialSignalKind.Landed, 7));
            Assert.AreEqual(0, flow.Index, "chưa đủ thời gian đọc");
            flow.Tick(0.5f);
            Assert.AreEqual(0, flow.Index);
            flow.Tick(0.6f);
            Assert.AreEqual(1, flow.Index);
            CollectionAssert.AreEqual(new[] { TutorialStepId.Launch }, completed);
        }

        [Test]
        public void Finished_FiresExactlyOnce_AndNotifyAfterwardsIgnored()
        {
            var flow = new TutorialFlow(Two());
            var finished = new List<bool>();
            flow.Finished += finished.Add;
            flow.Begin();
            flow.Notify(S(TutorialSignalKind.Launched));
            flow.Notify(S(TutorialSignalKind.Landed, 7));
            flow.Notify(S(TutorialSignalKind.Confirm));
            flow.Notify(S(TutorialSignalKind.Confirm));
            flow.Skip();
            CollectionAssert.AreEqual(new[] { false }, finished);
            Assert.IsNull(flow.Current);
        }

        [Test]
        public void Skip_FinishesOnce_WithSkippedTrue()
        {
            var flow = new TutorialFlow(Two());
            var finished = new List<bool>();
            flow.Finished += finished.Add;
            flow.Begin();
            flow.Skip();
            flow.Skip();
            CollectionAssert.AreEqual(new[] { true }, finished);
            Assert.IsTrue(flow.Skipped);
        }

        [Test]
        public void Begin_Range_StopsAtLastStep()
        {
            var flow = new TutorialFlow(TutorialSteps.CreateDefault());
            var started = new List<int>();
            flow.StepStarted += s => started.Add((int)s.id);
            flow.Begin(3, 4);
            Assert.AreEqual(3, flow.Index);
            flow.Notify(S(TutorialSignalKind.Landed, 3)); // Landed trước Launched trên không: không tính (ordered)
            flow.Tick(10f);
            Assert.AreEqual(3, flow.Index);
            flow.Notify(S(TutorialSignalKind.Launched, -1, 0));
            flow.Notify(S(TutorialSignalKind.Landed, 3));
            flow.Tick(10f);
            Assert.AreEqual(4, flow.Index);
            flow.Notify(S(TutorialSignalKind.WallBounced));
            flow.Notify(S(TutorialSignalKind.Landed, 4));
            flow.Tick(10f);
            Assert.IsTrue(flow.IsFinished);
            CollectionAssert.AreEqual(new[] { 3, 4 }, started);
        }

        [Test]
        public void Charges_GroundLaunchDoesNotCount()
        {
            var flow = new TutorialFlow(TutorialSteps.CreateDefault());
            flow.Begin(3, 3);
            flow.Notify(S(TutorialSignalKind.Launched, -1, 1)); // phóng từ đất
            flow.Notify(S(TutorialSignalKind.Landed, 3));
            flow.Tick(10f);
            Assert.IsTrue(flow.IsRunning);
        }

        [Test]
        public void DefaultSteps_FullPlaythrough_ReachesEnd()
        {
            var steps = TutorialSteps.CreateDefault();
            var flow = new TutorialFlow(steps);
            var finishedSkipped = new List<bool>();
            flow.Finished += finishedSkipped.Add;
            flow.Begin();
            for (var i = 0; i < steps.Count && flow.IsRunning; i++)
            {
                var step = flow.Current;
                foreach (var req in step.requirements)
                    for (var n = 0; n < req.count; n++)
                    {
                        var value = req.minValue != int.MinValue ? req.minValue : req.maxValue != int.MaxValue ? req.maxValue : 0;
                        flow.Notify(new TutorialSignal(req.kind, req.zoneId, value));
                    }
                flow.Tick(5f);
            }
            CollectionAssert.AreEqual(new[] { false }, finishedSkipped);
        }
    }
}
