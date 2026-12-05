using UnityEngine;

namespace Poinpy.UI
{
    /// <summary>Popup bật bằng <see cref="Open"/>: thẻ <c>content</c> phóng 0.85 → 1 và mờ vào trong 0.15s (thời gian thật, không bị timeScale).</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class PopupAnimator : MonoBehaviour
    {
        public const float Seconds = 0.15f;
        public const float StartScale = 0.85f;

        [Tooltip("Thẻ được phóng to; để trống thì dùng chính popup.")]
        [SerializeField] private RectTransform content;

        private CanvasGroup group;
        private float time = Seconds;

        public bool IsOpen => gameObject.activeSelf;

        public void Open() => gameObject.SetActive(true); // OnEnable bắt đầu hoạt cảnh

        public void Close() => gameObject.SetActive(false);

        private void OnEnable()
        {
            time = 0f;
            Apply(0f);
        }

        private void Update()
        {
            if (time >= Seconds) return;
            time += Time.unscaledDeltaTime;
            Apply(Mathf.Clamp01(time / Seconds));
        }

        private void Apply(float t)
        {
            if (group == null) group = GetComponent<CanvasGroup>();
            group.alpha = t;
            var target = content != null ? content : (RectTransform)transform;
            target.localScale = Vector3.one * Mathf.Lerp(StartScale, 1f, t);
        }
    }
}
