using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    /// <summary>
    /// Lớp chữ tối thiểu của tutorial (Phiên 4b): tiêu đề + 1–2 dòng hướng dẫn, nhắc ngắn, nút xác nhận (chỉ Welcome/Complete)
    /// và nút Bỏ qua. Phiên 4c thay bằng InstructionPanel + highlight + xác nhận Bỏ qua.
    /// </summary>
    public class TutorialHud : MonoBehaviour
    {
        [SerializeField] private LocalizedText titleText;
        [SerializeField] private LocalizedText bodyText;
        [SerializeField] private LocalizedText hintText;
        [SerializeField] private Button confirmButton;
        [SerializeField] private LocalizedText confirmLabel;
        [SerializeField] private Button skipButton;

        public event Action ConfirmClicked;
        public event Action SkipClicked;

        public string TitleKey => titleText != null ? titleText.Key : null;
        public string BodyKey => bodyText != null ? bodyText.Key : null;
        public bool ConfirmVisible => confirmButton != null && confirmButton.gameObject.activeSelf;

        private void Awake()
        {
            if (confirmButton != null) confirmButton.onClick.AddListener(() => ConfirmClicked?.Invoke());
            if (skipButton != null) skipButton.onClick.AddListener(() => SkipClicked?.Invoke());
            HideHint();
        }

        /// <param name="confirmKey">Khoá chuỗi của nút xác nhận; null = không có nút (bước chơi thật).</param>
        public void ShowStep(string titleKey, string bodyKey, string confirmKey)
        {
            titleText.Key = titleKey;
            bodyText.Key = bodyKey;
            HideHint();
            var hasConfirm = !string.IsNullOrEmpty(confirmKey);
            confirmButton.gameObject.SetActive(hasConfirm);
            if (hasConfirm) confirmLabel.Key = confirmKey;
        }

        public void ShowHint(string key)
        {
            hintText.Key = key;
            hintText.gameObject.SetActive(true);
        }

        public void HideHint()
        {
            if (hintText != null) hintText.gameObject.SetActive(false);
        }

        public void SetSkipVisible(bool visible)
        {
            if (skipButton != null) skipButton.gameObject.SetActive(visible);
        }
    }
}
