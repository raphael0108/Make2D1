using System;
using Poinpy.Core;
using Poinpy.Run;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    /// <summary>Bảng hồi sinh (§7): nền đen mờ, dòng báo theo <see cref="DeathCause"/>, đếm ngược, 3 nút.</summary>
    public class RevivePanel : MonoBehaviour
    {
        [SerializeField] private Image overlay;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private TMP_Text countdownText;
        [SerializeField] private Button reviveButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button homeButton;

        public event Action ReviveClicked;
        public event Action RestartClicked;
        public event Action HomeClicked;

        private void Awake()
        {
            reviveButton.onClick.AddListener(() => ReviveClicked?.Invoke());
            restartButton.onClick.AddListener(() => RestartClicked?.Invoke());
            homeButton.onClick.AddListener(() => HomeClicked?.Invoke());
        }

        public void Show(DeathCause cause, bool canAdRevive, float overlayAlpha)
        {
            var c = overlay.color;
            c.a = overlayAlpha;
            overlay.color = c;
            messageText.text = Localization.Get(ReviveRules.MessageKey(cause));
            reviveButton.gameObject.SetActive(canAdRevive);
            SetButtonsInteractable(true);
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);

        public void SetCountdown(float secondsLeft) => countdownText.text = Mathf.CeilToInt(secondsLeft).ToString();

        /// <summary>Khoá nút trong lúc quảng cáo đang chạy.</summary>
        public void SetButtonsInteractable(bool value)
        {
            reviveButton.interactable = value;
            restartButton.interactable = value;
            homeButton.interactable = value;
        }
    }
}
