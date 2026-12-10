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
        private CoopGameBootstrap game;
        private RectTransform[] dots;
        private RectTransform[] arrows;

        public RectTransform Band(int index) => bands[index];

        public static CoopZoneOverlay Create(Camera cam, float levelWidth, CoopGameBootstrap game = null)
        {
            var go = new GameObject("CoopZoneOverlay");
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -10; // dưới HUD
            var overlay = go.AddComponent<CoopZoneOverlay>();
            overlay.cam = cam;
            overlay.levelWidth = levelWidth;
            overlay.game = game;
            overlay.bands = new[] { overlay.MakeBand("P1", P1Color), overlay.MakeBand("P2", P2Color) };
            overlay.dots = new[] { overlay.MakeMarker("DotP1", P1Color, null), overlay.MakeMarker("DotP2", P2Color, null) };
            overlay.arrows = new[] { overlay.MakeMarker("ArrowP1", P1Color, ">"), overlay.MakeMarker("ArrowP2", P2Color, ">") };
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

        /// <summary>Chấm tròn (glyph == null) hoặc mũi tên chữ; neo góc dưới-trái, đặt bằng pixel màn hình.</summary>
        private RectTransform MakeMarker(string name, Color color, string glyph)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0.5f);
            if (glyph == null)
            {
                rt.sizeDelta = new Vector2(56f, 56f);
                var image = go.AddComponent<Image>();
                image.color = new Color(color.r, color.g, color.b, 0.75f);
                image.raycastTarget = false;
            }
            else
            {
                rt.sizeDelta = new Vector2(96f, 96f);
                var text = go.AddComponent<TextMeshProUGUI>();
                text.text = glyph;
                text.fontSize = 96;
                text.fontStyle = FontStyles.Bold;
                text.alignment = TextAlignmentOptions.Center;
                text.color = new Color(color.r, color.g, color.b, 0.9f);
                text.raycastTarget = false;
            }
            go.SetActive(false);
            return rt;
        }

        // Chấm màu tại điểm bắt đầu kéo; mũi tên ở mép vùng chỉ về nhân vật khi nhân vật đang ở nửa màn của người kia.
        private void UpdateMarkers()
        {
            var router = game != null ? game.Router : null;
            var roster = game != null ? game.Roster : null;
            if (router == null || roster == null) return;
            var zones = CoopLayout.Zones(Screen.width, Screen.height, game.BotPlayer2);
            for (var i = 0; i < 2; i++)
            {
                var active = router.IsActive(i, out var start, out _);
                dots[i].gameObject.SetActive(active);
                if (active) dots[i].anchoredPosition = start;

                var zone = zones[i];
                var show = false;
                if (zone.width > 1f && i < roster.Count && roster.Players[i].Life != null && !roster.Players[i].Life.IsDead)
                {
                    Vector2 sp = cam.WorldToScreenPoint(roster.Players[i].Transform.position);
                    if (!zone.Contains(sp))
                    {
                        show = true;
                        var edgeX = sp.x < zone.xMin ? zone.xMin + 60f : zone.xMax - 60f;
                        var y = Mathf.Clamp(sp.y, 80f, Screen.height - 80f);
                        var dir = sp - new Vector2(edgeX, y);
                        arrows[i].anchoredPosition = new Vector2(edgeX, y);
                        arrows[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
                    }
                }
                arrows[i].gameObject.SetActive(show);
            }
        }

        private void LateUpdate()
        {
            if (cam == null || Screen.width <= 0 || Screen.height <= 0) return;
            UpdateMarkers();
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
