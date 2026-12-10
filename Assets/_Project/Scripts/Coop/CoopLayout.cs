using System;
using UnityEngine;

namespace Poinpy.Coop
{
    /// <summary>
    /// Bố cục màn ngang Co-op 1 máy (phiên 5d, PHASE5_PLAN §3.4). Thuần để test.
    /// Cột chơi 12u ở giữa; vùng chạm = chia ĐÔI màn hình (nửa trái P1, nửa phải P2: kéo-thả ở đâu trong nửa của mình cũng được, kể cả trên cột chơi);
    /// hai dải hai bên cột chơi chỉ là chỗ vẽ lớp màu P1/P2 cho dễ thấy.
    /// </summary>
    public static class CoopLayout
    {
        /// <summary>Hai vùng chạm (pixel, gốc dưới-trái): [0] P1 nửa trái, [1] P2 nửa phải. Bot P2 bật: [0] toàn màn hình, [1] rỗng.</summary>
        public static Rect[] Zones(float screenWidth, float screenHeight, bool botPlayer2 = false)
        {
            // Bot điều khiển P2: P1 được cả màn hình (một người chơi thật), P2 không có vùng (Rect rỗng không chứa điểm nào).
            if (botPlayer2) return new[] { new Rect(0f, 0f, screenWidth, screenHeight), Rect.zero };
            var half = screenWidth * 0.5f;
            return new[] { new Rect(0f, 0f, half, screenHeight), new Rect(half, 0f, half, screenHeight) };
        }

        /// <summary>Bề rộng (pixel) cột chơi trên màn hình với camera ortho <paramref name="orthoSize"/> (nửa chiều cao).</summary>
        public static float ColumnPixelWidth(float screenWidth, float screenHeight, float levelWidth, float orthoSize)
        {
            if (screenHeight <= 0f || orthoSize <= 0f) return screenWidth;
            var visibleWidth = 2f * orthoSize * (screenWidth / screenHeight);
            return Mathf.Clamp(screenWidth * levelWidth / visibleWidth, 0f, screenWidth);
        }

        /// <summary>Hai dải hai bên cột chơi (pixel): [0] trái, [1] phải. Rộng 0 khi cột chơi chiếm cả màn hình (màn dọc).</summary>
        public static Rect[] SideBands(float screenWidth, float screenHeight, float levelWidth, float orthoSize)
        {
            var column = ColumnPixelWidth(screenWidth, screenHeight, levelWidth, orthoSize);
            var band = Mathf.Max(0f, (screenWidth - column) * 0.5f);
            return new[] { new Rect(0f, 0f, band, screenHeight), new Rect(screenWidth - band, 0f, band, screenHeight) };
        }
    }
}
