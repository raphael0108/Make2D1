using System;
using Poinpy.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    /// <summary>Game Over: tổng điểm, coin nhận được, Chơi lại / Về sảnh.</summary>
    public class GameOverPanel : MonoBehaviour
    {
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text coinsText;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button homeButton;

        public event Action RestartClicked;
        public event Action HomeClicked;

        private void Awake()
        {
            restartButton.onClick.AddListener(() => RestartClicked?.Invoke());
            homeButton.onClick.AddListener(() => HomeClicked?.Invoke());
        }

        public void Show(int score, int coins)
        {
            scoreText.text = $"{Localization.Get("gameover.score")}: {score}";
            coinsText.text = $"{Localization.Get("gameover.coins")}: {coins}";
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
