using Poinpy.Core;
using Poinpy.Meta;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    /// <summary>Khung buff của skin: mỗi dòng từ <see cref="SkinLoadout.BuffLines"/>; không có buff → "Không có buff".</summary>
    public class SkinBuffPanel : MonoBehaviour
    {
        [SerializeField] private TMP_Text[] lines;
        [SerializeField] private TMP_Text noneLine;
        [Tooltip("Thu gọn chiều cao theo số dòng đang hiện (giữ nguyên mép TRÊN) – Home: không có buff thì khung chỉ cao 1 dòng.")]
        [SerializeField] private bool collapseToContent;

        private bool topCaptured;
        private float topY;

        public int VisibleLines { get; private set; }

        public void Show(SkinLoadout loadout)
        {
            var buffs = loadout.BuffLines();
            VisibleLines = Mathf.Min(buffs.Count, lines.Length);
            for (var i = 0; i < lines.Length; i++)
            {
                var visible = i < buffs.Count;
                lines[i].gameObject.SetActive(visible);
                if (visible) lines[i].text = Localization.Format(buffs[i].LocalizationKey, buffs[i].Value);
            }
            if (noneLine != null)
            {
                noneLine.gameObject.SetActive(buffs.Count == 0);
                noneLine.text = Localization.Get("buff.skin.none");
            }
            if (collapseToContent) FitHeight();
        }

        /// <summary>Chiều cao khung hiện tại (test).</summary>
        public float Height => ((RectTransform)transform).sizeDelta.y;

        private void FitHeight()
        {
            var rt = (RectTransform)transform;
            if (!topCaptured)
            {
                topY = rt.anchoredPosition.y + (1f - rt.pivot.y) * rt.sizeDelta.y;
                topCaptured = true;
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
            var height = LayoutUtility.GetPreferredHeight(rt);
            if (height <= 0f) return;
            rt.sizeDelta = new Vector2(rt.sizeDelta.x, height);
            rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, topY - (1f - rt.pivot.y) * height);
        }
    }
}
