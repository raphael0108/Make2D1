using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.Coop
{
    /// <summary>
    /// Lớp màu vùng điều khiển P1 (cam, trái) / P2 (xanh, phải) phủ hai dải hai bên cột chơi (5d). Chỉ để nhìn: không nhận chạm (chia chạm do
    /// <c>PointerZoneRouter</c> theo nửa màn hình). Bám theo cỡ ortho hiện tại của camera nên dải co giãn khi zoom.
    /// </summary>
    public sealed class CoopZoneOverlay : MonoBehaviour
    {
        public static readonly Color P1Color = new Color(1f, 0.75f, 0.45f);
        public static readonly Color P2Color = new Color(0.55f, 0.8f, 1f);
        private const float BandAlpha = 0.18f;

        private RectTransform[] bands;
        private Camera cam;
        private float levelWidth;

        public RectTransform Band(int index) => bands[index];

        public static CoopZoneOverlay Create(Camera cam, float levelWidth)
        {
            var go = new GameObject("CoopZoneOverlay");
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -10; // dưới HUD
            var overlay = go.AddComponent<CoopZoneOverlay>();
            overlay.cam = cam;
            overlay.levelWidth = levelWidth;
            overlay.bands = new[] { overlay.MakeBand("P1", P1Color), overlay.MakeBand("P2", P2Color) };
            return overlay;
        }

        private RectTransform MakeBand(string label, Color color)
        {
            var go = new GameObject("Band" + label, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);
            var image = go.GetComponent<Image>();
            image.color = new Color(color.r, color.g, color.b, BandAlpha);
            image.raycastTarget = false;

            var textGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            textGo.transform.SetParent(go.transform, false);
            var text = textGo.GetComponent<TextMeshProUGUI>();
            text.text = label;
            text.fontSize = 64;
            text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(color.r, color.g, color.b, 0.6f);
            text.raycastTarget = false;
            var rt = (RectTransform)textGo.transform;
            rt.anchorMin = new Vector2(0f, 0.08f);
            rt.anchorMax = new Vector2(1f, 0.2f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return (RectTransform)go.transform;
        }

        private void LateUpdate()
        {
            if (cam == null || Screen.width <= 0 || Screen.height <= 0) return;
            var rects = CoopLayout.SideBands(Screen.width, Screen.height, levelWidth, cam.orthographicSize);
            for (var i = 0; i < 2; i++)
            {
                var r = rects[i];
                bands[i].anchorMin = new Vector2(r.xMin / Screen.width, 0f);
                bands[i].anchorMax = new Vector2(r.xMax / Screen.width, 1f);
                bands[i].offsetMin = bands[i].offsetMax = Vector2.zero;
                bands[i].gameObject.SetActive(r.width > 1f);
            }
        }
    }
}
