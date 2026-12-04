using System;
using Poinpy.Core;
using Poinpy.Run;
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
        [Tooltip("Nền đục sau chữ combo; bật/tắt cùng chữ.")]
        [SerializeField] private GameObject comboBackdrop;
        [SerializeField] private TMP_Text launchesText;
        [SerializeField] private TMP_Text stageLabelText;
        [Tooltip("Đồng hồ Speed Rush mm:ss; ẩn ở ải khác.")]
        [SerializeField] private TMP_Text timerText;
        [SerializeField] private Color timerColor = Color.white;
        [SerializeField] private Color timerWarningColor = new Color(1f, 0.25f, 0.2f);
        [SerializeField] private BiomeCatalog catalog;
        [SerializeField] private Button pauseButton;

        private const float WarningBlinkHz = 3f;

        private bool timerWarning;

        public event Action PauseClicked;

        private void Awake()
        {
            if (pauseButton != null) pauseButton.onClick.AddListener(() => PauseClicked?.Invoke());
            SetCombo(1f);
            if (timerText != null) timerText.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!timerWarning || timerText == null) return;
            // Nhấp nháy theo thời gian thật (vẫn chạy khi Pause).
            var on = Mathf.FloorToInt(Time.unscaledTime * WarningBlinkHz * 2f) % 2 == 0;
            var c = timerWarningColor;
            c.a = on ? 1f : 0.35f;
            timerText.color = c;
        }

        private void OnEnable()
        {
            GameEvents.ScoreChanged += OnScore;
            GameEvents.StageCoinsChanged += OnCoins;
            GameEvents.ComboChanged += OnCombo;
            GameEvents.LaunchChargesChanged += OnCharges;
            GameEvents.StageStarted += OnStageStarted;
            GameEvents.StageTimerChanged += OnTimer;
        }

        private void OnDisable()
        {
            GameEvents.ScoreChanged -= OnScore;
            GameEvents.StageCoinsChanged -= OnCoins;
            GameEvents.ComboChanged -= OnCombo;
            GameEvents.LaunchChargesChanged -= OnCharges;
            GameEvents.StageStarted -= OnStageStarted;
            GameEvents.StageTimerChanged -= OnTimer;
        }

        public void SetInteractable(bool value)
        {
            if (pauseButton != null) pauseButton.interactable = value;
        }

        private void OnScore(int score) => scoreText.text = score.ToString();

        private void OnCoins(int coins) => coinsText.text = coins.ToString();

        private void OnCombo(int count, float multiplier) => SetCombo(multiplier);

        private void OnCharges(int remaining, int max) => launchesText.text = $"{remaining}/{max}";

        private void OnTimer(float remainingSeconds, bool warning)
        {
            if (timerText == null) return;
            var visible = remainingSeconds >= 0f;
            timerText.gameObject.SetActive(visible);
            timerWarning = visible && warning;
            if (!visible) return;
            timerText.text = StageTimer.Format(remainingSeconds);
            if (!timerWarning) timerText.color = timerColor;
        }

        private void OnStageStarted(int index, int total, StageType type, int biome)
        {
            if (stageLabelText == null) return;
            var biomeConfig = catalog != null ? catalog.Get(biome) : null;
            var biomeName = biomeConfig != null ? Localization.Get(biomeConfig.nameKey) : string.Empty;
            stageLabelText.text = Localization.Format("hud.stage_label", biomeName, index + 1, total);
        }

        private void SetCombo(float multiplier)
        {
            if (comboText == null) return;
            var visible = multiplier > 1f;
            comboText.gameObject.SetActive(visible);
            if (comboBackdrop != null) comboBackdrop.SetActive(visible);
            if (visible) comboText.text = Localization.Format("hud.combo", multiplier.ToString("0.0#"));
        }
    }
}
