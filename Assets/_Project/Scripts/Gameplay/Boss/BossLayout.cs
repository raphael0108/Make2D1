using System;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Hình học thuần của boss bất tử (GDD #45): kích thước theo bề ngang màn, neo dưới hàng HUD, đung đưa ngang,
    /// khoảng trống phía trên Portal và độ dày skill theo tiến độ độ cao. Không phụ thuộc Unity.
    /// </summary>
    public static class BossLayout
    {
        /// <summary>Bề rộng boss = tỷ lệ × bề ngang giữa hai tường.</summary>
        public static float Width(float levelWidth, float widthRatio) => levelWidth * widthRatio;

        /// <summary>Hệ số phóng prefab (rộng <paramref name="prefabWidth"/>) tới bề rộng đích.</summary>
        public static float Scale(float prefabWidth, float targetWidth) => prefabWidth <= 0f ? 1f : targetWidth / prefabWidth;

        /// <summary>Phần trên cùng của khung nhìn dành cho hàng HUD (u).</summary>
        public static float HudReserve(float viewHeight, float hudRatio) => viewHeight * hudRatio;

        /// <summary>Tâm Y của boss: đỉnh boss nằm ngay dưới hàng HUD.</summary>
        public static float AnchorY(float cameraY, float viewHeight, float hudRatio, float bossHeight) =>
            cameraY + viewHeight * 0.5f - HudReserve(viewHeight, hudRatio) - bossHeight * 0.5f;

        /// <summary>Khoảng từ Portal tới mép trên camera ở ải Boss: HUD + boss + khoảng trống Portal–đáy boss.</summary>
        public static float TopAbovePortal(float viewHeight, float hudRatio, float bossHeight, float portalClearance) =>
            HudReserve(viewHeight, hudRatio) + bossHeight + portalClearance;

        /// <summary>Độ lệch ngang nhẹ qua lại; luôn nằm trong lòng màn (boss không chạm tường).</summary>
        public static float SwayX(float centerX, float levelWidth, float bossWidth, float range, float speed, float time)
        {
            var half = Math.Max(0f, (levelWidth - bossWidth) * 0.5f) * Math.Min(1f, Math.Max(0f, range));
            return centerX + half * (float)Math.Sin(time * speed);
        }

        /// <summary>Số lượng skill tại tiến độ 0..1: tăng tối đa <paramref name="bonus"/> (0.5 = +50%) ở đỉnh ải, tối thiểu 1, chặn <paramref name="cap"/>.</summary>
        public static int Scale(int baseCount, float progress, float bonus, int cap)
        {
            var p = Math.Min(1f, Math.Max(0f, progress));
            var n = (int)(baseCount * (1f + Math.Max(0f, bonus) * p) + 0.5f);
            return Math.Max(1, Math.Min(cap, n));
        }
    }
}
