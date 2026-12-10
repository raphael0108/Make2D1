using System;
using System.Collections.Generic;
using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Chia các chạm của MỘT nguồn con trỏ vật lý cho nhiều người chơi theo vùng màn hình: chạm <b>bắt đầu</b> (Began) trong vùng của người nào
    /// thì thuộc người đó tới khi nhả (theo id ngón). Chạm Began ngoài mọi vùng, hoặc khi vùng đã có một ngón đang giữ, bị bỏ qua.
    /// Mỗi frame đọc nguồn gốc đúng một lần dù có nhiều <see cref="ZonedPointerSource"/> cùng hỏi.
    /// </summary>
    public sealed class PointerZoneRouter
    {
        private readonly IPointerSource inner;
        private readonly Rect[] zones;
        private readonly Func<int> frame;
        private readonly Dictionary<int, int> owner = new Dictionary<int, int>();
        private readonly bool[] zoneBusy;
        private readonly List<PointerSample>[] perZone;
        private readonly List<PointerSample> raw = new List<PointerSample>();
        private int pumpedFrame = int.MinValue;
        private readonly Vector2[] startPos;
        private readonly Vector2[] curPos;

        public PointerZoneRouter(IPointerSource inner, Rect[] zones, Func<int> frameProvider = null)
        {
            this.inner = inner;
            this.zones = zones;
            frame = frameProvider ?? (() => Time.frameCount);
            zoneBusy = new bool[zones.Length];
            startPos = new Vector2[zones.Length];
            curPos = new Vector2[zones.Length];
            perZone = new List<PointerSample>[zones.Length];
            for (var i = 0; i < zones.Length; i++) perZone[i] = new List<PointerSample>();
        }

        public int ZoneCount => zones.Length;

        /// <summary>Vùng đang có ngón giữ? Kèm điểm bắt đầu kéo và vị trí hiện tại (pixel) – để vẽ chấm/mũi tên chỉ dẫn.</summary>
        public bool IsActive(int zone, out Vector2 start, out Vector2 current)
        {
            start = startPos[zone];
            current = curPos[zone];
            return zoneBusy[zone];
        }

        public IPointerSource Source(int zone) => new ZonedPointerSource(this, zone);

        internal int Take(int zone, List<PointerSample> buffer)
        {
            Pump();
            var list = perZone[zone];
            var count = list.Count;
            buffer.AddRange(list);
            list.Clear();
            return count;
        }

        private void Pump()
        {
            var now = frame();
            if (now == pumpedFrame) return;
            pumpedFrame = now;
            raw.Clear();
            inner.GetSamples(raw);
            foreach (var s in raw)
            {
                if (s.Phase == PointerPhase.Began)
                {
                    var z = ZoneAt(s.ScreenPos);
                    if (z < 0 || zoneBusy[z]) continue;
                    owner[s.Id] = z;
                    zoneBusy[z] = true;
                    startPos[z] = s.ScreenPos;
                }
                if (!owner.TryGetValue(s.Id, out var zone)) continue;
                perZone[zone].Add(s);
                curPos[zone] = s.ScreenPos;
                if (s.Phase == PointerPhase.Ended || s.Phase == PointerPhase.Canceled)
                {
                    owner.Remove(s.Id);
                    zoneBusy[zone] = false;
                }
            }
        }

        private int ZoneAt(Vector2 p)
        {
            for (var i = 0; i < zones.Length; i++) if (zones[i].Contains(p)) return i;
            return -1;
        }
    }
}
