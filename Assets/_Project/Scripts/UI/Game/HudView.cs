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
        [Tooltip("Khung nền tối bo góc của đồng hồ (cha của timerText); đỏ nhấp nháy khi cảnh báo.")]
        [SerializeField] private Image timerPlate;
        [SerializeField] private Color timerPlateColor = new Color(0.08f, 0.05f, 0.18f, 0.92f);
        [SerializeField] private Color timerWarningColor = new Color(0.85f, 0.1f, 0.1f, 0.95f);
        [SerializeField] private BiomeCatalog catalog;
        [SerializeField] private Button pauseButton;

        private const float WarningBlinkHz = 3f;

        private bool timerWarning;

        public event Action PauseClicked;

        private void Awake()
        {
            if (pauseButton != null) pauseButton.onClick.AddListener(() => PauseClicked?.Invoke());
            SetCombo(1f);
            SetTimerVisible(false);
        }

        private void Update()
        {
            if (!timerWarning || timerPlate == null) return;
            // Nhấp nháy khung đỏ theo thời gian thật (vẫn chạy khi Pause).
            var on = Mathf.FloorToInt(Time.unscaledTime * WarningBlinkHz * 2f) % 2 == 0;
            timerPlate.color = on ? timerWarningColor : timerPlateColor;
        }

        private void SetTimerVisible(bool visible)
        {
            if (timerPlate != null) timerPlate.gameObject.SetActive(visible);
            else if (timerText != null) timerText.gameObject.SetActive(visible);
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
            SetTimerVisible(visible);
            timerWarning = visible && warning;
            if (!visible) return;
            timerText.text = StageTimer.Format(remainingSeconds);
            if (!timerWarning && timerPlate != null) timerPlate.color = timerPlateColor;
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
