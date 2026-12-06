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
        [Tooltip("Hàng icon buff roguelike (HorizontalLayoutGroup). Mỗi buff = một bản sao của buffChipTemplate.")]
        [SerializeField] private RectTransform buffRow;
        [Tooltip("Mẫu icon buff: gốc = Image nền, con 'Icon' (Image) và 'Count' (TMP_Text). Tắt sẵn trong scene.")]
        [SerializeField] private GameObject buffChipTemplate;
        [Tooltip("Mục khiên Legendary, con ĐẦU của buffRow (cùng kiểu icon + xN). Chỉ hiện khi còn khiên.")]
        [SerializeField] private GameObject shieldChip;

        private const float WarningBlinkHz = 3f;
        private const float SpentChipAlpha = 0.35f;

        private bool timerWarning;
        private string stageLabelKey;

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
            Localization.LanguageChanged += ApplyStageLabelOverride;
            GameEvents.StageTimerChanged += OnTimer;
            GameEvents.BuffsChanged += OnBuffs;
            GameEvents.ShieldsChanged += OnShields;
        }

        private void OnShields(int remaining, int max)
        {
            if (shieldChip == null) return;
            // Hết khiên (hoặc skin không có khiên) → ẩn hẳn; layout của buffRow tự dồn lại.
            shieldChip.SetActive(max > 0 && remaining > 0);
            var count = shieldChip.transform.Find("Count");
            if (count != null) count.GetComponent<TMP_Text>().text = "x" + remaining;
        }

        private void OnBuffs(System.Collections.Generic.IReadOnlyList<BuffChip> chips)
        {
            if (buffRow == null || buffChipTemplate == null) return;
            for (var i = buffRow.childCount - 1; i >= 0; i--)
            {
                var child = buffRow.GetChild(i).gameObject;
                if (child != buffChipTemplate && child != shieldChip) Destroy(child);
            }
            foreach (var chip in chips)
            {
                var go = Instantiate(buffChipTemplate, buffRow);
                go.name = "BuffChip";
                go.SetActive(true);
                var icon = go.transform.Find("Icon").GetComponent<Image>();
                icon.sprite = chip.Icon;
                icon.enabled = chip.Icon != null;
                var count = go.transform.Find("Count").GetComponent<TMP_Text>();
                count.text = chip.Count > 1 ? "x" + chip.Count : string.Empty;
                if (chip.Spent)
                {
                    var plate = go.GetComponent<Image>();
                    plate.color = WithAlpha(plate.color, SpentChipAlpha);
                    icon.color = WithAlpha(icon.color, SpentChipAlpha);
                }
            }
        }

        private static Color WithAlpha(Color c, float a)
        {
            c.a = a;
            return c;
        }

        private void OnDisable()
        {
            GameEvents.ScoreChanged -= OnScore;
            GameEvents.StageCoinsChanged -= OnCoins;
            GameEvents.ComboChanged -= OnCombo;
            GameEvents.LaunchChargesChanged -= OnCharges;
            GameEvents.StageStarted -= OnStageStarted;
            Localization.LanguageChanged -= ApplyStageLabelOverride;
            GameEvents.StageTimerChanged -= OnTimer;
            GameEvents.BuffsChanged -= OnBuffs;
            GameEvents.ShieldsChanged -= OnShields;
        }

        /// <summary>Tutorial không có menu Tạm dừng: ẩn nút.</summary>
        public void SetPauseVisible(bool visible)
        {
            if (pauseButton != null) pauseButton.gameObject.SetActive(visible);
        }

        public void SetInteractable(bool value)
        {
            if (pauseButton != null) pauseButton.interactable = value;
        }

        private void OnScore(int score) => scoreText.text = score.ToString();

        private void OnCoins(int coins) => coinsText.text = CoinFormat.Short(coins);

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

        /// <summary>Tutorial: nhãn ải cố định theo khoá chuỗi (vd. "Hướng dẫn") thay vì "Khu Vườn – Ải n/m". null = về nhãn ải thường.</summary>
        public void SetStageLabelKey(string key)
        {
            stageLabelKey = key;
            ApplyStageLabelOverride();
        }

        private void ApplyStageLabelOverride()
        {
            if (stageLabelText != null && !string.IsNullOrEmpty(stageLabelKey)) stageLabelText.text = Localization.Get(stageLabelKey);
        }

        private void OnStageStarted(int index, int total, StageType type, int biome)
        {
            if (stageLabelText == null) return;
            if (!string.IsNullOrEmpty(stageLabelKey))
            {
                ApplyStageLabelOverride();
                return;
            }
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
