using System;
using Poinpy.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    /// <summary>HUD ải: điểm, coin, hệ số combo (chỉ khi &gt; 1), lượt phóng còn lại, nút tạm dừng. Nghe <see cref="GameEvents"/>.</summary>
    public class HudView : MonoBehaviour
    {
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text coinsText;
        [SerializeField] private TMP_Text comboText;
        [SerializeField] private TMP_Text launchesText;
        [SerializeField] private Button pauseButton;

        public event Action PauseClicked;

        private void Awake()
        {
            if (pauseButton != null) pauseButton.onClick.AddListener(() => PauseClicked?.Invoke());
            SetCombo(1f);
        }

        private void OnEnable()
        {
            GameEvents.ScoreChanged += OnScore;
            GameEvents.StageCoinsChanged += OnCoins;
            GameEvents.ComboChanged += OnCombo;
            GameEvents.LaunchChargesChanged += OnCharges;
        }

        private void OnDisable()
        {
            GameEvents.ScoreChanged -= OnScore;
            GameEvents.StageCoinsChanged -= OnCoins;
            GameEvents.ComboChanged -= OnCombo;
            GameEvents.LaunchChargesChanged -= OnCharges;
        }

        public void SetInteractable(bool value)
        {
            if (pauseButton != null) pauseButton.interactable = value;
        }

        private void OnScore(int score) => scoreText.text = score.ToString();

        private void OnCoins(int coins) => coinsText.text = coins.ToString();

        private void OnCombo(int count, float multiplier) => SetCombo(multiplier);

        private void OnCharges(int remaining, int max) => launchesText.text = $"{remaining}/{max}";

        private void SetCombo(float multiplier)
        {
            if (comboText == null) return;
            var visible = multiplier > 1f;
            comboText.gameObject.SetActive(visible);
            if (visible) comboText.text = Localization.Format("hud.combo", multiplier.ToString("0.0#"));
        }
    }
}
