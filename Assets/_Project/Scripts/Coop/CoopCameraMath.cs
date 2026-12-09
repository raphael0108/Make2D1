using System;
using Poinpy.Gameplay;

namespace Poinpy.Coop
{
    /// <summary>Toán camera Co-op (thuần): tâm dọc = giữa hai người, zoom theo khoảng cách dọc tới tâm, vạch rơi nhóm = đáy khung − lề.</summary>
    public static class CoopCameraMath
    {
        public static float FocusY(float y0, float y1) => (y0 + y1) * 0.5f;

        /// <summary>
        /// <c>orthographicSize</c>: đủ cho người xa tâm nhất + lề, kẹp [zoomMin, zoomMax']; zoomMax' = max(zoomMax, nửa (dây tối đa + lề)) để người treo
        /// luôn trong khung (trần RopeRange làm dây không dài vô hạn). Sàn cuối cùng: phải thấy trọn bề rộng cột chơi (màn dọc/đổi tỉ lệ) –
        /// sàn này thắng zoomMax vì cột chơi bị cắt thì không chơi được.
        /// </summary>
        public static float OrthoSize(float focusY, float y0, float y1, float padding, float zoomMin, float zoomMax,
            float ropeEffectiveMax, float levelWidth, float widthMargin, float aspect)
        {
            var needed = Math.Max(Math.Abs(y0 - focusY), Math.Abs(y1 - focusY)) + Math.Max(0f, padding);
            var max = Math.Max(zoomMax, RopeRules.MinZoomMaxForRope(ropeEffectiveMax, padding));
            var zoom = Math.Min(Math.Max(needed, zoomMin), max);
            return Math.Max(zoom, CameraFraming.OrthoSize(levelWidth, widthMargin, aspect));
        }

        /// <summary>Y của vạch rơi nhóm (đáy khung camera − lề). Người dưới vạch (và không được dây giữ) coi là rơi vực.</summary>
        public static float GroupFallLineY(float cameraY, float orthoSize, float margin) => cameraY - orthoSize - margin;
    }
}
