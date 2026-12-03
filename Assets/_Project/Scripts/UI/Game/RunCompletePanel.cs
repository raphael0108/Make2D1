using System;
using Poinpy.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    /// <summary>Thắng trọn run (#21, #29): tổng điểm, coin nhận (đã ×2), Huy hiệu, Chơi lại / Về sảnh.</summary>
    public class RunCompletePanel : MonoBehaviour
    {
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text coinsText;
        [SerializeField] private TMP_Text badgesText;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button homeButton;

        public event Action RestartClicked;
        public event Action HomeClicked;

        private void Awake()
        {
            restartButton.onClick.AddListener(() => RestartClicked?.Invoke());
            homeButton.onClick.AddListener(() => HomeClicked?.Invoke());
        }

        public void Show(int score, int coins, int badges)
        {
            scoreText.text = Localization.Format("runcomplete.score", score);
            coinsText.text = Localization.Format("runcomplete.coins", coins);
            badgesText.text = Localization.Format("runcomplete.badges", badges);
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
