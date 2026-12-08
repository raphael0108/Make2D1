using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    /// <summary>
    /// Giữ popup nhiều hàng (Cài đặt) nằm gọn trong màn ở mọi tỉ lệ/ngôn ngữ: thẻ cao vừa nội dung nhưng không quá
    /// <see cref="maxScreenFraction"/> chiều cao canvas; nội dung dài hơn thì vùng giữa cuộn được (tiêu đề + nút Đóng đứng yên).
    /// Chạy khi mở và khi canvas đổi kích thước (xoay màn hình, đổi tỉ lệ).
    /// </summary>
    public class ScrollablePopupFitter : MonoBehaviour
    {
        [SerializeField] private RectTransform card;
        [SerializeField] private RectTransform viewport;
        [SerializeField] private RectTransform content;
        [SerializeField] private ScrollRect scroll;
        [Tooltip("Phần cố định phía trên vùng cuộn (đệm + tiêu đề).")]
        [SerializeField] private float header = 180f;
        [Tooltip("Phần cố định phía dưới (nút Đóng + đệm).")]
        [SerializeField] private float footer = 210f;
        [Range(0.5f, 1f)] [SerializeField] private float maxScreenFraction = 0.92f;

        private Vector2 lastCanvasSize;

        public PopupFitResult Last { get; private set; }
        public RectTransform Card => card;
        public RectTransform Content => content;
        public ScrollRect Scroll => scroll;

        private void OnEnable() => Refit();

        private void Update()
        {
            var size = CanvasSize();
            if (size != lastCanvasSize) Refit();
        }

        private Vector2 CanvasSize()
        {
            var canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return Vector2.zero;
            return ((RectTransform)canvas.rootCanvas.transform).rect.size;
        }

        /// <summary>Tính lại theo canvas hiện tại.</summary>
        public void Refit()
        {
            var size = CanvasSize();
            lastCanvasSize = size;
            if (size.y > 0f) Fit(size.y);
        }

        /// <summary>Tính lại với chiều cao canvas cho trước (test các tỉ lệ màn).</summary>
        public PopupFitResult Fit(float canvasHeight)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            Last = PopupFit.Compute(content.rect.height, header, footer, canvasHeight * maxScreenFraction);
            card.sizeDelta = new Vector2(card.sizeDelta.x, Last.CardHeight);
            viewport.sizeDelta = new Vector2(viewport.sizeDelta.x, Last.ViewportHeight);
            scroll.vertical = Last.Scrollable;
            if (!Last.Scrollable) content.anchoredPosition = Vector2.zero;
            return Last;
        }
    }
}
