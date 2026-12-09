using System.Collections.Generic;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Gameplay;
using UnityEngine;

namespace Poinpy.Tests
{
    /// <summary>5b: logic thuần của seam đa người chơi (chia chạm theo vùng, death policy Solo, roster rỗng).</summary>
    public class PlayerRosterSeamTests
    {
        private sealed class FakeSource : IPointerSource
        {
            public readonly List<PointerSample> Queue = new List<PointerSample>();
            public int Reads;
            public bool DivePressed => false;

            public int GetSamples(List<PointerSample> buffer)
            {
                Reads++;
                var n = Queue.Count;
                buffer.AddRange(Queue);
                Queue.Clear();
                return n;
            }
        }

        // Màn 1000x500: vùng 0 = nửa trái, vùng 1 = nửa phải.
        private static readonly Rect[] Zones = { new Rect(0, 0, 500, 500), new Rect(500, 0, 500, 500) };
        private int frame;
        private FakeSource fake;
        private PointerZoneRouter router;
        private IPointerSource p1, p2;

        [SetUp]
        public void SetUp()
        {
            frame = 0;
            fake = new FakeSource();
            router = new PointerZoneRouter(fake, Zones, () => frame);
            p1 = router.Source(0);
            p2 = router.Source(1);
        }

        private static PointerSample S(int id, PointerPhase phase, float x, float y = 100f) => new PointerSample(id, phase, new Vector2(x, y));

        private List<PointerSample> Read(IPointerSource source)
        {
            var list = new List<PointerSample>();
            source.GetSamples(list);
            return list;
        }

        [Test]
        public void Touch_BeganInZone_BelongsToThatPlayerUntilReleased_EvenWhenSlidingIntoOtherZone()
        {
            fake.Queue.Add(S(1, PointerPhase.Began, 100));
            Assert.AreEqual(1, Read(p1).Count);
            frame++;
            fake.Queue.Add(S(1, PointerPhase.Moved, 800)); // trượt sang vùng P2 vẫn là của P1
            Assert.AreEqual(0, Read(p2).Count);
            Assert.AreEqual(1, Read(p1).Count);
            frame++;
            fake.Queue.Add(S(1, PointerPhase.Ended, 800));
            Assert.AreEqual(1, Read(p1).Count);
        }

        [Test]
        public void TwoFingersInDifferentZones_RoutedSeparately_InOneFrame()
        {
            fake.Queue.Add(S(1, PointerPhase.Began, 100));
            fake.Queue.Add(S(2, PointerPhase.Began, 900));
            var a = Read(p1);
            var b = Read(p2);
            Assert.AreEqual(1, a.Count);
            Assert.AreEqual(1, a[0].Id);
            Assert.AreEqual(1, b.Count);
            Assert.AreEqual(2, b[0].Id);
            Assert.AreEqual(1, fake.Reads, "Nguồn gốc chỉ được đọc một lần mỗi frame dù hai vùng cùng hỏi.");
        }

        [Test]
        public void ThirdFinger_InBusyZone_IsIgnored_AndZoneFreesAfterRelease()
        {
            fake.Queue.Add(S(1, PointerPhase.Began, 100));
            Read(p1);
            frame++;
            fake.Queue.Add(S(2, PointerPhase.Began, 200));
            fake.Queue.Add(S(2, PointerPhase.Moved, 210));
            Assert.AreEqual(0, Read(p1).Count, "Ngón thứ hai trong vùng đã có ngón giữ bị bỏ qua.");
            frame++;
            fake.Queue.Add(S(1, PointerPhase.Ended, 100));
            Assert.AreEqual(1, Read(p1).Count);
            frame++;
            fake.Queue.Add(S(3, PointerPhase.Began, 300));
            Assert.AreEqual(1, Read(p1).Count, "Vùng đã nhả → nhận ngón mới.");
        }

        [Test]
        public void Touch_BeganOutsideAllZones_IsIgnored_AndNeverOwnsLaterSamples()
        {
            fake.Queue.Add(S(1, PointerPhase.Began, 2000));
            fake.Queue.Add(S(1, PointerPhase.Moved, 100));
            Assert.AreEqual(0, Read(p1).Count);
            Assert.AreEqual(0, Read(p2).Count);
        }

        [Test]
        public void Canceled_ReleasesZone()
        {
            fake.Queue.Add(S(MouseId, PointerPhase.Began, 700));
            Read(p2);
            frame++;
            fake.Queue.Add(S(MouseId, PointerPhase.Canceled, 700));
            Assert.AreEqual(1, Read(p2).Count);
            frame++;
            fake.Queue.Add(S(5, PointerPhase.Began, 650));
            Assert.AreEqual(1, Read(p2).Count);
        }

        private const int MouseId = LegacyPointerSource.MouseId;

        [Test]
        public void SoloDeathPolicy_AlwaysTeamDown_ForAnyCause()
        {
            foreach (DeathCause cause in System.Enum.GetValues(typeof(DeathCause)))
                Assert.AreEqual(DeathDecision.TeamDown, SoloDeathPolicy.Instance.Decide(new PlayerRoster(null), null, cause));
        }

        [Test]
        public void EmptyRoster_HasNoPrimary_AndIsNeverAllDead()
        {
            var roster = new PlayerRoster(null);
            Assert.AreEqual(0, roster.Count);
            Assert.IsNull(roster.Primary);
            Assert.IsFalse(roster.AllDead);
            Assert.IsFalse(roster.AnyDead);
            Assert.IsNull(PlayerRoster.Solo(null).Primary);
        }

        [Test]
        public void SlowMoAllowed_DefaultsTrue_ForSolo()
        {
            Assert.IsTrue(TimeScaleService.SlowMoAllowed, "Mặc định phải cho slow-mo (Solo).");
        }
    }
}
