using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Bong bóng khiên quanh player, vẽ bằng code (Q7, art thật ở Phase 7): nhấp nháy nhẹ khi còn khiên;
    /// vỡ = phóng to + mờ dần. Hiển thị trên sprite player một bậc.
    /// </summary>
    public class ShieldBubbleView : MonoBehaviour
    {
        private const int TextureSize = 128;
        private const float BaseScale = 2.2f;
        private const float PulseAmount = 0.05f;
        private const float PulseHz = 1.6f;
        private const float BreakSeconds = 0.3f;
        private const float BreakScale = 1.6f;
        private const float BubbleAlpha = 0.5f;
        private static readonly Color BubbleColor = new Color(0.45f, 0.8f, 1f, 1f);

        private static Sprite sprite;

        private SpriteRenderer bubbleRenderer;
        private bool active;
        private float breakTimer = -1f;

        /// <summary>Bong bóng đang hiện ở trạng thái "còn khiên" (không tính lúc đang vỡ).</summary>
        public bool IsShown => active && breakTimer < 0f && bubbleRenderer != null && bubbleRenderer.enabled;

        public static ShieldBubbleView Create(Transform player)
        {
            var go = new GameObject("ShieldBubble");
            go.transform.SetParent(player, false);
            var view = go.AddComponent<ShieldBubbleView>();
            view.bubbleRenderer = go.AddComponent<SpriteRenderer>();
            view.bubbleRenderer.sprite = GetSprite();
            var body = player.GetComponentInChildren<SpriteRenderer>();
            if (body != null)
            {
                view.bubbleRenderer.sortingLayerID = body.sortingLayerID;
                view.bubbleRenderer.sortingOrder = body.sortingOrder + 1;
            }
            view.Apply(BubbleAlpha, 1f);
            view.bubbleRenderer.enabled = false;
            return view;
        }

        public void SetActive(bool value)
        {
            active = value;
            if (value)
            {
                breakTimer = -1f;
                bubbleRenderer.enabled = true;
            }
            else if (breakTimer < 0f)
            {
                bubbleRenderer.enabled = false;
            }
        }

        /// <summary>Phát hiệu ứng vỡ (gọi sau khi khiên vừa bị trừ; <see cref="SetActive"/>(false) lúc hết khiên không cắt hiệu ứng).</summary>
        public void PlayBreak()
        {
            breakTimer = 0f;
            bubbleRenderer.enabled = true;
        }

        private void Update()
        {
            if (breakTimer >= 0f)
            {
                breakTimer += Time.unscaledDeltaTime;
                var t = Mathf.Clamp01(breakTimer / BreakSeconds);
                Apply(BubbleAlpha * (1f - t), Mathf.Lerp(1f, BreakScale, t));
                if (t >= 1f)
                {
                    breakTimer = -1f;
                    bubbleRenderer.enabled = active;
                }
                return;
            }
            if (!active) return;
            var pulse = 1f + PulseAmount * Mathf.Sin(Time.unscaledTime * PulseHz * Mathf.PI * 2f);
            Apply(BubbleAlpha, pulse);
        }

        private void Apply(float alpha, float scale)
        {
            var c = BubbleColor;
            c.a = alpha;
            bubbleRenderer.color = c;
            transform.localScale = Vector3.one * (BaseScale * scale);
        }

        /// <summary>Vòng tròn: lõi gần trong suốt, viền sáng dần ra mép.</summary>
        private static Sprite GetSprite()
        {
            if (sprite != null) return sprite;
            var tex = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };
            var half = TextureSize * 0.5f;
            var pixels = new Color32[TextureSize * TextureSize];
            for (var y = 0; y < TextureSize; y++)
            {
                for (var x = 0; x < TextureSize; x++)
                {
                    var d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half)) / half;
                    var edge = Mathf.Clamp01((1f - d) * half / 2f); // mép mịn ~2px
                    var a = d < 1f ? Mathf.Lerp(0.12f, 0.9f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.6f, 1f, d))) * edge : 0f;
                    pixels[y * TextureSize + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            sprite = Sprite.Create(tex, new Rect(0, 0, TextureSize, TextureSize), new Vector2(0.5f, 0.5f), TextureSize);
            sprite.name = "ShieldBubble";
            return sprite;
        }
    }
}
