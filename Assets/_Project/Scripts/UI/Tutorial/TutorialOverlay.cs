using System;
using Poinpy.Core;
using Poinpy.Run;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    /// <summary>
    /// Toàn bộ lớp hướng dẫn trên màn Tutorial (PHASE4_PLAN §3.5): khung hướng dẫn (tiêu đề + 1–2 dòng + dòng nhắc), lớp tối chặn chạm ngoài vùng
    /// (<see cref="SpotlightMask"/>), viền sáng quanh mục tiêu, gợi ý Tap/Drag (<see cref="HintGesture"/>), nút Bỏ qua + hộp xác nhận.
    /// Khung CỐ ĐỊNH một chỗ (đáy ngay trên ô Lượt phóng, trong safe area; chiều cao co theo nội dung – <see cref="TutorialPanelPlacement"/>):
    /// không đổi chỗ theo bước/nhân vật, chỉ mờ xuống khi player/vùng highlight nằm sau khung; đổi bước thì chữ fade vào.
    /// <see cref="ShowStep"/> luôn dọn sạch mọi thứ của bước trước trước khi hiện bước mới, và <see cref="HideAll"/> tắt hết –
    /// không có đường nào để chữ/gợi ý của bước cũ còn sót lại.
    /// </summary>
    public class TutorialOverlay : MonoBehaviour
    {
        private const float PlayerHalfWidth = 0.12f;
        private const float PlayerHalfHeight = 0.07f;
        private const float PanelDimRate = 10f;
        private const float GlowPaddingViewport = 0.01f;
        private const float GlowPulseHz = 1.2f;
        private static readonly Vector2 GestureAnchor = new Vector2(0.5f, 0.4f);

        [SerializeField] private RectTransform panel;
        [Tooltip("CanvasGroup của khung: alpha mờ xuống khi che player/highlight (không đổi chỗ).")]
        [SerializeField] private CanvasGroup panelGroup;
        [SerializeField] private LocalizedText titleText;
        [SerializeField] private LocalizedText bodyText;
        [SerializeField] private LocalizedText hintLine;
        [SerializeField] private Button confirmButton;
        [SerializeField] private LocalizedText confirmLabel;
        [SerializeField] private Button skipButton;
        [Tooltip("Nền khung: chỉ nhận chạm (đóng thẻ ghi chú) ở bước ghi chú; các bước khác để chạm xuyên xuống game (vùng ngắm).")]
        [SerializeField] private Image panelImage;
        [SerializeField] private Button noteButton;
        [SerializeField] private SpotlightMask mask;
        [SerializeField] private HintGesture gesture;
        [SerializeField] private Image glow;
        [SerializeField] private ConfirmPopup skipPopup;
        [Tooltip("Màn kết \"Bạn đã sẵn sàng!\": phủ tối toàn màn, chữ to giữa màn, chạm bất kỳ đâu để tiếp.")]
        [SerializeField] private GameObject finale;
        [SerializeField] private LocalizedText finaleTitle;
        [SerializeField] private LocalizedText finaleBody;
        [SerializeField] private Button finaleButton;
        [Tooltip("Ô lượt phóng của HUD (khung đứng ngay trên ô này; highlight bước Lượt phóng).")]
        [SerializeField] private RectTransform chargesTarget;

        private Camera cam;
        private Transform player;
        private float dimAlpha = 0.35f;
        private float textFadeSeconds = 0.2f;
        private float textFade = 1f;
        private bool alwaysOpaque;
        private bool hasConfirm;
        private bool layoutDirty = true;
        private float lastLayoutWidth = -1f;
        private TMP_Text title, body, hint;
        private bool hasGlowWorld;
        private Rect glowWorld;
        private bool useChargesGlow;
        private float hintLineUntil = float.PositiveInfinity;
        private readonly Vector3[] corners = new Vector3[4];

        public event Action ConfirmClicked;
        public event Action SkipClicked;
        public event Action NoteTapped;

        public string TitleKey => titleText != null ? titleText.Key : null;
        public string BodyKey => bodyText != null ? bodyText.Key : null;
        public string HintLineKey => hintLine != null && hintLine.gameObject.activeSelf ? hintLine.Key : null;
        public bool PanelVisible => panel != null && panel.gameObject.activeSelf;
        public bool ConfirmVisible => confirmButton != null && confirmButton.gameObject.activeInHierarchy;
        public bool SkipVisible => skipButton != null && skipButton.gameObject.activeInHierarchy;
        public bool NoteTappable => noteButton != null && noteButton.interactable && panelImage != null && panelImage.raycastTarget;
        public SpotlightMask Mask => mask;
        public HintGesture Gesture => gesture;
        public bool GlowVisible => glow != null && glow.gameObject.activeSelf;
        /// <summary>Độ đục hiện tại của khung (1 = rõ; <c>tutorialPanelDimAlpha</c> khi che player/highlight).</summary>
        public float PanelAlpha => panelGroup != null ? panelGroup.alpha : 1f;
        public Button SkipButton => skipButton;
        public bool FinaleVisible => finale != null && finale.activeSelf;
        public string FinaleTitleKey => finaleTitle != null ? finaleTitle.Key : null;
        public bool IsSkipPromptOpen => skipPopup != null && skipPopup.IsOpen;

        private void Awake()
        {
            if (confirmButton != null) confirmButton.onClick.AddListener(() => ConfirmClicked?.Invoke());
            if (skipButton != null) skipButton.onClick.AddListener(() => SkipClicked?.Invoke());
            if (noteButton != null) noteButton.onClick.AddListener(() => NoteTapped?.Invoke());
            if (finaleButton != null) finaleButton.onClick.AddListener(() => NoteTapped?.Invoke());
            title = titleText != null ? titleText.GetComponent<TMP_Text>() : null;
            body = bodyText != null ? bodyText.GetComponent<TMP_Text>() : null;
            hint = hintLine != null ? hintLine.GetComponent<TMP_Text>() : null;
            HideAll();
        }

        /// <summary>Camera game + player để tính vị trí viewport (mờ khung khi che player, đặt highlight/gợi ý theo thế giới).</summary>
        public void Bind(Camera gameCamera, Transform playerTransform, float panelDimAlpha, float fadeSeconds)
        {
            cam = gameCamera;
            player = playerTransform;
            dimAlpha = Mathf.Clamp01(panelDimAlpha);
            textFadeSeconds = Mathf.Max(0f, fadeSeconds);
        }

        // ---------- Bước ----------

        /// <param name="confirmKey">Khoá chuỗi nút xác nhận (Welcome/Complete); null = không có nút.</param>
        public void ShowStep(TutorialStepSpec step, string confirmKey)
        {
            ClearVisuals();
            if (finale != null) finale.SetActive(false);
            panel.gameObject.SetActive(true);
            if (panel.parent is RectTransform safe) PlaceAboveLaunchBox(safe); // đúng chỗ ngay từ frame đầu của bước
            titleText.Key = step.titleKey;
            bodyText.Key = step.bodyKey;

            hasConfirm = !string.IsNullOrEmpty(confirmKey);
            confirmButton.gameObject.SetActive(hasConfirm);
            if (hasConfirm) confirmLabel.Key = confirmKey;
            panelImage.raycastTarget = step.isNote;
            if (noteButton != null) noteButton.interactable = step.isNote;
            skipButton.gameObject.SetActive(true);

            // Khung đứng yên; chỉ chữ fade vào. Bước ghi chú/xác nhận không có gì phía sau cần nhìn → khung luôn rõ.
            alwaysOpaque = hasConfirm || step.isNote;
            textFade = textFadeSeconds > 0f ? 0f : 1f;
            ApplyTextAlpha();
            layoutDirty = true;

            if (step.gate.hasPressArea) mask.Show(step.gate.pressArea);
            useChargesGlow = step.highlight == TutorialHighlight.HudCharges && chargesTarget != null;
            if (step.hintKind == TutorialHintKind.Drag && step.demoDrag.sqrMagnitude > 0.0001f) ShowDragHint(step.demoDrag);
        }

        /// <summary>Màn kết: tắt khung hướng dẫn (và nút Bỏ qua trong đó), phủ tối toàn màn, hiện chữ to giữa màn.</summary>
        public void ShowFinale(TutorialStepSpec step)
        {
            ClearVisuals();
            if (panel != null) panel.gameObject.SetActive(false);
            if (skipPopup != null) skipPopup.Close();
            finaleTitle.Key = step.titleKey;
            finaleBody.Key = step.bodyKey;
            finale.SetActive(true);
        }

        private void ShowDragHint(Vector2 demoDrag)
        {
            if (cam == null) return;
            var height = 2f * cam.orthographicSize;
            var width = height * cam.aspect;
            var from = GestureAnchor;
            var to = from - new Vector2(demoDrag.x / width, demoDrag.y / height); // ngón tay đi NGƯỢC hướng bay
            to = new Vector2(Mathf.Clamp(to.x, 0.08f, 0.92f), Mathf.Clamp(to.y, 0.08f, 0.92f));
            gesture.ShowDrag(from, to);
        }

        /// <summary>Vòng chạm (bước Dậm xuống) – chỉ gọi khi player đang trên không.</summary>
        public void SetTapPrompt(bool on)
        {
            if (on) gesture.ShowTap(GestureAnchor);
            else if (gesture.IsTap) gesture.Hide();
        }

        public void SetGlowWorld(Rect worldRect)
        {
            glowWorld = worldRect;
            hasGlowWorld = true;
        }

        /// <summary>Dòng nhắc ngắn dưới chữ chính (vd. "Bay xuyên bục không hồi lượt!"); tự ẩn sau <paramref name="seconds"/> giây thật.</summary>
        public void ShowHintLine(string key, float seconds)
        {
            hintLine.Key = key;
            hintLine.gameObject.SetActive(true);
            hintLineUntil = Time.unscaledTime + seconds;
            layoutDirty = true;
        }

        public void HideHintLine()
        {
            hintLineUntil = float.PositiveInfinity;
            if (hintLine != null) hintLine.gameObject.SetActive(false);
            layoutDirty = true;
        }

        /// <summary>Tắt gợi ý/lớp tối/viền sáng/dòng nhắc (không tắt khung chữ).</summary>
        public void ClearVisuals()
        {
            if (mask != null) mask.Hide();
            if (gesture != null) gesture.Hide();
            if (glow != null) glow.gameObject.SetActive(false);
            hasGlowWorld = false;
            useChargesGlow = false;
            HideHintLine();
        }

        /// <summary>Tắt toàn bộ lớp hướng dẫn (hết bước / kết thúc).</summary>
        public void HideAll()
        {
            ClearVisuals();
            if (panel != null) panel.gameObject.SetActive(false);
            if (finale != null) finale.SetActive(false);
            if (skipPopup != null) skipPopup.Close();
        }

        // ---------- Bỏ qua ----------

        public void ShowSkipPrompt(string message, Action yes)
        {
            if (skipPopup != null) skipPopup.Show(message, yes);
        }

        public void CloseSkipPrompt()
        {
            if (skipPopup != null) skipPopup.Close();
        }

        // ---------- Mỗi frame ----------

        private void LateUpdate()
        {
            if (hintLine != null && hintLine.gameObject.activeSelf && Time.unscaledTime >= hintLineUntil) HideHintLine();
            if (!PanelVisible) return;

            var glowView = UpdateGlow();
            UpdatePanel(glowView);
        }

        private Rect? UpdateGlow()
        {
            if (glow == null) return null;
            Rect? view = null;
            if (hasGlowWorld && cam != null)
            {
                var a = cam.WorldToViewportPoint(new Vector3(glowWorld.xMin, glowWorld.yMin, 0f));
                var b = cam.WorldToViewportPoint(new Vector3(glowWorld.xMax, glowWorld.yMax, 0f));
                view = Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
            }
            else if (useChargesGlow)
            {
                view = ViewportOf(chargesTarget);
            }

            if (!view.HasValue)
            {
                glow.gameObject.SetActive(false);
                return null;
            }
            var r = view.Value;
            glow.gameObject.SetActive(true);
            var rt = glow.rectTransform;
            rt.anchorMin = new Vector2(r.xMin - GlowPaddingViewport * 0.5f, r.yMin - GlowPaddingViewport);
            rt.anchorMax = new Vector2(r.xMax + GlowPaddingViewport * 0.5f, r.yMax + GlowPaddingViewport);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * GlowPulseHz * Mathf.PI * 2f);
            var c = glow.color;
            c.a = Mathf.Lerp(0.18f, 0.5f, pulse);
            glow.color = c;
            return r;
        }

        private Rect ViewportOf(RectTransform target)
        {
            target.GetWorldCorners(corners); // Canvas Overlay: world = pixel màn hình
            var w = Mathf.Max(1f, Screen.width);
            var h = Mathf.Max(1f, Screen.height);
            return Rect.MinMaxRect(corners[0].x / w, corners[0].y / h, corners[2].x / w, corners[2].y / h);
        }

        private void UpdatePanel(Rect? highlight)
        {
            var safe = panel.parent as RectTransform;
            if (safe == null) return;

            PlaceAboveLaunchBox(safe);
            var width = panel.rect.width;
            if (layoutDirty || !Mathf.Approximately(width, lastLayoutWidth)) LayoutContent(width);

            if (textFade < 1f)
            {
                textFade = textFadeSeconds > 0f ? Mathf.Min(1f, textFade + Time.unscaledDeltaTime / textFadeSeconds) : 1f;
                ApplyTextAlpha();
            }

            Rect? playerRect = null;
            if (cam != null && player != null)
            {
                var p = cam.WorldToViewportPoint(player.position);
                playerRect = TutorialPanelPlacement.Around(new Vector2(p.x, p.y), new Vector2(PlayerHalfWidth, PlayerHalfHeight));
            }
            var target = TutorialPanelPlacement.TargetAlpha(alwaysOpaque, ViewportOf(panel), playerRect, highlight, dimAlpha);
            if (panelGroup != null)
                panelGroup.alpha = Mathf.Lerp(panelGroup.alpha, target, 1f - Mathf.Exp(-PanelDimRate * Time.unscaledDeltaTime));
        }

        private void ApplyTextAlpha()
        {
            var a = textFade * textFade * (3f - 2f * textFade); // smoothstep
            if (title != null) title.alpha = a;
            if (body != null) body.alpha = a;
        }

        /// <summary>Xếp tiêu đề (cùng hàng nút Bỏ qua), mô tả, dòng nhắc từ trên xuống; chiều cao khung = vừa nội dung (nút xác nhận neo đáy khung).</summary>
        private void LayoutContent(float panelWidth)
        {
            lastLayoutWidth = panelWidth;
            layoutDirty = false;
            if (title == null || body == null) return;
            var hintOn = hint != null && hint.gameObject.activeSelf;

            var titleH = MeasuredHeight(title, TutorialPanelPlacement.TitleWidth(panelWidth));
            var bodyH = MeasuredHeight(body, TutorialPanelPlacement.BodyWidth(panelWidth));
            var hintH = hintOn ? MeasuredHeight(hint, TutorialPanelPlacement.BodyWidth(panelWidth)) : 0f;

            var y = TutorialPanelPlacement.PadTop;
            Stretch(title.rectTransform, y, titleH, TutorialPanelPlacement.PadX,
                TutorialPanelPlacement.PadX + TutorialPanelPlacement.SkipWidth + TutorialPanelPlacement.SkipMargin);
            y += TutorialPanelPlacement.HeaderHeight(titleH) + TutorialPanelPlacement.LineGap;
            Stretch(body.rectTransform, y, bodyH, TutorialPanelPlacement.PadX, TutorialPanelPlacement.PadX);
            y += bodyH;
            if (hintOn)
            {
                y += TutorialPanelPlacement.LineGap;
                Stretch(hint.rectTransform, y, hintH, TutorialPanelPlacement.PadX, TutorialPanelPlacement.PadX);
            }

            panel.sizeDelta = new Vector2(0f, TutorialPanelPlacement.PanelHeight(titleH, bodyH, hintH, hasConfirm));
        }

        private static float MeasuredHeight(TMP_Text text, float width) =>
            text == null || string.IsNullOrEmpty(text.text) ? 0f : text.GetPreferredValues(text.text, width, 0f).y;

        /// <summary>Kéo giãn ngang giữa hai lề, đỉnh cách mép trên khung <paramref name="top"/>, cao <paramref name="height"/>.</summary>
        private static void Stretch(RectTransform rt, float top, float height, float left, float right)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.offsetMin = new Vector2(left, -(top + height));
            rt.offsetMax = new Vector2(-right, -top);
        }

        /// <summary>Đáy khung = đỉnh ô Lượt phóng + khoảng hở (đo ở toạ độ safe area nên đúng mọi tỉ lệ màn); không có ô đó thì dùng mốc dự phòng.</summary>
        private void PlaceAboveLaunchBox(RectTransform safe)
        {
            float bottom;
            if (chargesTarget != null)
            {
                chargesTarget.GetWorldCorners(corners);
                var topLeft = safe.InverseTransformPoint(corners[1]);
                bottom = Mathf.Max(0f, topLeft.y - safe.rect.yMin) + TutorialPanelPlacement.GapAboveLaunchBox;
            }
            else
            {
                bottom = safe.rect.height * TutorialPanelPlacement.FallbackBottom;
            }
            panel.anchorMin = new Vector2(TutorialPanelPlacement.SideMargin, 0f);
            panel.anchorMax = new Vector2(1f - TutorialPanelPlacement.SideMargin, 0f);
            panel.pivot = new Vector2(0.5f, 0f);
            panel.anchoredPosition = new Vector2(0f, bottom);
        }
    }
}
