using System.Collections.Generic;

namespace Poinpy.Gameplay
{
    /// <summary>Con trỏ của một vùng; tạo qua <see cref="PointerZoneRouter.Source"/>. Phím/nút dậm dùng chung không gán cho vùng nào (Co-op dậm bằng chạm nhanh trong vùng).</summary>
    public sealed class ZonedPointerSource : IPointerSource
    {
        private readonly PointerZoneRouter router;
        private readonly int zone;

        internal ZonedPointerSource(PointerZoneRouter router, int zone)
        {
            this.router = router;
            this.zone = zone;
        }

        public bool DivePressed => false;

        public int GetSamples(List<PointerSample> buffer) => router.Take(zone, buffer);
    }
}
