using UnityEngine;

namespace Poinpy.UI
{
    /// <summary>
    /// Bố cục khung hướng dẫn (thuần, test được). Khung CỐ ĐỊNH một chỗ: đáy khung ngay trên ô Lượt phóng, trong safe area, rộng theo
    /// <see cref="SideMargin"/>; chiều cao co theo nội dung (<see cref="PanelHeight"/>). Khi player/vùng highlight nằm sau khung thì khung mờ xuống
    /// (<see cref="TargetAlpha"/>) thay vì đổi chỗ. Mọi Rect của phần mờ ở toạ độ viewport (0..1, gốc dưới-trái).
    /// </summary>
    public static class TutorialPanelPlacement
    {
        /// <summary>Lề trái/phải của khung so với safe area (tỉ lệ chiều rộng).</summary>
        public const float SideMargin = 0.04f;
        /// <summary>Khoảng hở (đơn vị canvas) giữa đáy khung và đỉnh ô Lượt phóng.</summary>
        public const float GapAboveLaunchBox = 14f;
        /// <summary>Đáy khung khi không có ô Lượt phóng để bám (tỉ lệ chiều cao safe area).</summary>
        public const float FallbackBottom = 0.15f;

        // Lề trong của khung (đơn vị canvas 1080 rộng).
        public const float PadX = 32f;
        public const float PadTop = 18f;
        public const float PadBottom = 20f;
        public const float LineGap = 6f;
        public const float SkipWidth = 150f;
        public const float SkipHeight = 56f;
        public const float SkipMargin = 14f;
        public const float ConfirmHeight = 110f;
        public const float ConfirmWidth = 520f;

        /// <summary>Chỉ mờ khi phần chồng lên khung lớn hơn chừng này (diện tích viewport²) – lướt qua mép không làm khung nhấp nháy.</summary>
        public const float MinOverlapArea = 0.0008f;

        /// <summary>Chiều cao hàng đầu (tiêu đề + nút Bỏ qua cùng hàng): cao hơn trong hai.</summary>
        public static float HeaderHeight(float titleHeight) => Mathf.Max(titleHeight, SkipHeight - PadTop * 0.5f);

        /// <summary>Tiêu đề rộng bao nhiêu: chừa chỗ cho nút Bỏ qua ở góc phải.</summary>
        public static float TitleWidth(float panelWidth) => Mathf.Max(0f, panelWidth - PadX * 2f - SkipWidth - SkipMargin);

        public static float BodyWidth(float panelWidth) => Mathf.Max(0f, panelWidth - PadX * 2f);

        /// <summary>Chiều cao khung = đủ tiêu đề + mô tả (+ dòng nhắc, nút xác nhận nếu có) + lề; không dư khoảng trống.</summary>
        public static float PanelHeight(float titleHeight, float bodyHeight, float hintHeight, bool hasConfirm)
        {
            var h = PadTop + HeaderHeight(titleHeight) + LineGap + bodyHeight + PadBottom;
            if (hintHeight > 0f) h += LineGap + hintHeight;
            if (hasConfirm) h += LineGap + ConfirmHeight;
            return h;
        }

        public static float OverlapArea(Rect a, Rect b)
        {
            var w = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin);
            var h = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
            return w > 0f && h > 0f ? w * h : 0f;
        }

        /// <summary>Có thứ quan trọng (player, vùng highlight) nằm sau khung không.</summary>
        public static bool Blocks(Rect panel, Rect? player, Rect? highlight) =>
            (player.HasValue && OverlapArea(panel, player.Value) > MinOverlapArea)
            || (highlight.HasValue && OverlapArea(panel, highlight.Value) > MinOverlapArea);

        /// <summary>Độ đục đích của khung: <paramref name="dimAlpha"/> khi bị che thứ quan trọng, 1 khi không (bước ghi chú/xác nhận luôn 1).</summary>
        public static float TargetAlpha(bool alwaysOpaque, Rect panel, Rect? player, Rect? highlight, float dimAlpha) =>
            !alwaysOpaque && Blocks(panel, player, highlight) ? Mathf.Clamp01(dimAlpha) : 1f;

        /// <summary>Player (viewport) + nửa kích thước đệm quanh nó; player bay nên chừa rộng hơn thân thật.</summary>
        public static Rect Around(Vector2 viewportPoint, Vector2 halfSize) =>
            new Rect(viewportPoint - halfSize, halfSize * 2f);
    }
}
