using System.Collections.Generic;

namespace Poinpy.Meta
{
    /// <summary>Chọn skin P2 ở Hub (Q10): quay vòng trong các skin đã sở hữu (được trùng P1). Thuần để test.</summary>
    public static class SkinCycler
    {
        /// <summary>Skin kế (<paramref name="step"/> = +1) / trước (−1) trong <paramref name="owned"/>, quay vòng; <paramref name="current"/> không có trong danh sách → phần tử đầu. Danh sách rỗng → null.</summary>
        public static string Step(IReadOnlyList<string> owned, string current, int step)
        {
            if (owned == null || owned.Count == 0) return null;
            var index = -1;
            for (var i = 0; i < owned.Count; i++) if (owned[i] == current) { index = i; break; }
            if (index < 0) return owned[0];
            var next = ((index + step) % owned.Count + owned.Count) % owned.Count;
            return owned[next];
        }
    }
}
