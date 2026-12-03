using System.Collections;
using UnityEngine;

namespace Poinpy.UI
{
    /// <summary>Phủ đen toàn màn hình để che việc dựng ải (PHASE2_PLAN §2). Dùng thời gian thật nên chạy được khi game đóng băng.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class ScreenFader : MonoBehaviour
    {
        private CanvasGroup group;

        public bool IsBlack => group != null && group.alpha >= 0.999f;

        private void Awake()
        {
            group = GetComponent<CanvasGroup>();
            group.blocksRaycasts = false;
        }

        public void SetBlack(bool black)
        {
            if (group == null) group = GetComponent<CanvasGroup>();
            group.alpha = black ? 1f : 0f;
            group.blocksRaycasts = black;
        }

        public IEnumerator FadeTo(float targetAlpha, float seconds)
        {
            group.blocksRaycasts = true;
            var start = group.alpha;
            var t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = Mathf.Lerp(start, targetAlpha, Mathf.Clamp01(t / seconds));
                yield return null;
            }
            group.alpha = targetAlpha;
            group.blocksRaycasts = targetAlpha > 0.001f;
        }

        public IEnumerator FadeOut(float seconds) => FadeTo(1f, seconds);

        public IEnumerator FadeIn(float seconds) => FadeTo(0f, seconds);
    }
}
