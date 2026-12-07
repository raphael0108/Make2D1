using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Sprite hạt vẽ bằng code (trắng, nhuộm màu lúc phát) – không phụ thuộc art: ô vuông pixel, chấm mềm, vòng, sao 4 cánh.
    /// Mỗi sprite có kích thước thế giới 1 unit (nhân localScale để đổi cỡ).
    /// </summary>
    public static class VfxSprites
    {
        private static Sprite square;
        private static Sprite dot;
        private static Sprite ring;
        private static Sprite star;

        public static Sprite Square => square != null ? square : square = Build(2, FilterMode.Point, (x, y, n) => 1f);

        public static Sprite Dot => dot != null ? dot : dot = Build(16, FilterMode.Bilinear, (x, y, n) =>
        {
            var d = Dist(x, y, n);
            return Mathf.Clamp01((0.5f - d) * 6f);
        });

        public static Sprite Ring => ring != null ? ring : ring = Build(64, FilterMode.Bilinear, (x, y, n) =>
        {
            var d = Dist(x, y, n);
            var outer = Mathf.Clamp01((0.5f - d) * 40f);
            var inner = Mathf.Clamp01((d - 0.4f) * 40f);
            return outer * inner;
        });

        /// <summary>Sao lấp lánh 4 cánh (hai đường chéo mảnh giao nhau).</summary>
        public static Sprite Star => star != null ? star : star = Build(16, FilterMode.Point, (x, y, n) =>
        {
            var dx = Mathf.Abs(x - (n - 1) * 0.5f) / (n * 0.5f);
            var dy = Mathf.Abs(y - (n - 1) * 0.5f) / (n * 0.5f);
            return dx + dy < 1f && Mathf.Min(dx, dy) < 0.22f ? 1f : 0f;
        });

        private static float Dist(int x, int y, int n)
        {
            var dx = (x + 0.5f) / n - 0.5f;
            var dy = (y + 0.5f) / n - 0.5f;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        private static Sprite Build(int size, FilterMode filter, System.Func<int, int, int, float> alpha)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = filter,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
                name = "VfxSprite",
            };
            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha(x, y, size));
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }
    }
}
