using Poinpy.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    /// <summary>
    /// Cài đặt (Hub): âm lượng Nhạc / Hiệu ứng (ghi save khi nhả tay hoặc đóng popup), ngôn ngữ vi/en (đổi chữ ngay + ghi save),
    /// "Hiện mục tiêu ải" bật/tắt, và nút "Xem lại hướng dẫn" (HubController mở màn Tutorial Hub).
    /// </summary>
    public class SettingsPopup : MonoBehaviour
    {
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private Button viButton;
        [SerializeField] private Button enButton;
        [SerializeField] private Image viImage;
        [SerializeField] private Image enImage;
        [SerializeField] private Button goalButton;
        [SerializeField] private Image goalImage;
        [SerializeField] private LocalizedText goalStateText;
        [SerializeField] private Button replayButton;

        private static readonly Color Selected = new Color(1f, 0.58f, 0.12f);
        private static readonly Color Idle = new Color(0.22f, 0.58f, 0.98f);
        private static readonly Color On = new Color(0.25f, 0.65f, 0.35f);
        private static readonly Color Off = new Color(0.45f, 0.45f, 0.5f);

        private bool wired;
        private bool volumeDirty;

        public Button ReplayButton => replayButton;
        public Slider MusicSlider => musicSlider;
        public Slider SfxSlider => sfxSlider;
        public bool StageGoalOn { get; private set; } = true;

        private static SaveSystem Save => SaveSystem.Instance;

        private void Wire()
        {
            if (wired) return;
            wired = true;
            musicSlider.onValueChanged.AddListener(_ => volumeDirty = true);
            sfxSlider.onValueChanged.AddListener(_ => volumeDirty = true);
            foreach (var slider in new[] { musicSlider, sfxSlider })
            {
                var notifier = slider.GetComponent<SliderReleaseNotifier>() ?? slider.gameObject.AddComponent<SliderReleaseNotifier>();
                notifier.Released += FlushVolumes;
            }
            viButton.onClick.AddListener(() => SelectLanguage(SaveSettings.LanguageVi));
            enButton.onClick.AddListener(() => SelectLanguage(SaveSettings.LanguageEn));
            goalButton.onClick.AddListener(() => SetStageGoal(!StageGoalOn));
        }

        private void OnEnable()
        {
            Wire();
            var settings = Save != null ? Save.Data.settings : new SaveSettings();
            musicSlider.SetValueWithoutNotify(settings.musicVolume);
            sfxSlider.SetValueWithoutNotify(settings.sfxVolume);
            volumeDirty = false;
            StageGoalOn = settings.showStageGoal;
            ShowLanguage(Localization.Language);
            ShowStageGoal();
        }

        private void OnDisable() => FlushVolumes();

        /// <summary>Ghi âm lượng đang chọn vào save (nếu có thay đổi).</summary>
        public void FlushVolumes()
        {
            if (!volumeDirty) return;
            volumeDirty = false;
            if (Save != null) Save.SetVolumes(musicSlider.value, sfxSlider.value);
        }

        /// <summary>
        /// Đổi ngôn ngữ ngay toàn UI (LocalizedText nghe <see cref="Localization.LanguageChanged"/>; các màn vẽ bằng code nghe
        /// SaveSystem.Changed) rồi ghi save.
        /// </summary>
        public void SelectLanguage(string language)
        {
            if (!SaveSettings.IsValidLanguage(language)) return;
            Localization.SetLanguage(language);
            ShowLanguage(language);
            if (Save != null) Save.SetLanguage(language);
        }

        public void SetStageGoal(bool on)
        {
            StageGoalOn = on;
            ShowStageGoal();
            if (Save != null) Save.SetShowStageGoal(on);
        }

        private void ShowLanguage(string language)
        {
            viImage.color = language == SaveSettings.LanguageVi ? Selected : Idle;
            enImage.color = language == SaveSettings.LanguageEn ? Selected : Idle;
        }

        private void ShowStageGoal()
        {
            goalImage.color = StageGoalOn ? On : Off;
            goalStateText.Key = StageGoalOn ? "settings.on" : "settings.off";
        }
    }
}
