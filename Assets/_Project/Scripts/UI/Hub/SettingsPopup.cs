using Poinpy.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    /// <summary>
    /// Cài đặt (Hub): âm lượng Nhạc / Hiệu ứng (ghi save khi nhả tay hoặc đóng popup), ngôn ngữ vi/en (đổi chữ ngay + ghi save),
    /// "Hiện mục tiêu ải" + "Rung màn hình" bật/tắt, và nút "Xem lại hướng dẫn" (HubController mở màn Tutorial Hub).
    /// </summary>
    public class SettingsPopup : MonoBehaviour
    {
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private Button viButton;
        [SerializeField] private Button enButton;
        [SerializeField] private UiSkinElement viElement;
        [SerializeField] private UiSkinElement enElement;
        [SerializeField] private Button goalButton;
        [SerializeField] private UiSwitch goalSwitch;
        [SerializeField] private Button shakeButton;
        [SerializeField] private UiSwitch shakeSwitch;
        [SerializeField] private Outline viOutline;
        [SerializeField] private Outline enOutline;
        [SerializeField] private TMP_Text viLabel;
        [SerializeField] private TMP_Text enLabel;
        [SerializeField] private Button replayButton;

        private static readonly Color IdleText = new Color(1f, 1f, 1f, 0.6f);

        private bool wired;
        private bool volumeDirty;

        public Button ReplayButton => replayButton;
        public Slider MusicSlider => musicSlider;
        public Slider SfxSlider => sfxSlider;
        public bool StageGoalOn { get; private set; } = true;
        public bool ScreenShakeOn { get; private set; } = true;

        private static SaveSystem Save => SaveSystem.Instance;

        private void Wire()
        {
            if (wired) return;
            wired = true;
            musicSlider.onValueChanged.AddListener(_ => OnVolumeDragged());
            sfxSlider.onValueChanged.AddListener(_ => OnVolumeDragged());
            foreach (var slider in new[] { musicSlider, sfxSlider })
            {
                var notifier = slider.GetComponent<SliderReleaseNotifier>() ?? slider.gameObject.AddComponent<SliderReleaseNotifier>();
                notifier.Released += FlushVolumes;
            }
            // Nhả slider SFX: phát một tiếng mẫu để nghe mức vừa chọn.
            sfxSlider.GetComponent<SliderReleaseNotifier>().Released += () => AudioManager.Play(SfxId.SliderSample);
            viButton.onClick.AddListener(() => SelectLanguage(SaveSettings.LanguageVi));
            enButton.onClick.AddListener(() => SelectLanguage(SaveSettings.LanguageEn));
            goalButton.onClick.AddListener(() => SetStageGoal(!StageGoalOn));
            shakeButton.onClick.AddListener(() => SetScreenShake(!ScreenShakeOn));
        }

        /// <summary>Kéo slider: mixer đổi ngay (nghe được lúc đang kéo); save chỉ ghi khi nhả tay / đóng.</summary>
        private void OnVolumeDragged()
        {
            volumeDirty = true;
            if (AudioManager.Instance != null) AudioManager.Instance.SetVolumes(musicSlider.value, sfxSlider.value);
        }

        private void OnEnable()
        {
            Wire();
            var settings = Save != null ? Save.Data.settings : new SaveSettings();
            musicSlider.SetValueWithoutNotify(settings.musicVolume);
            sfxSlider.SetValueWithoutNotify(settings.sfxVolume);
            volumeDirty = false;
            StageGoalOn = settings.showStageGoal;
            ScreenShakeOn = settings.screenShake;
            ShowLanguage(Localization.Language);
            ShowStageGoal();
            ShowScreenShake();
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

        /// <summary>Bật/tắt rung màn hình (<see cref="Poinpy.Gameplay.CameraShake"/> đọc save); lưu ngay.</summary>
        public void SetScreenShake(bool on)
        {
            ScreenShakeOn = on;
            ShowScreenShake();
            if (Save != null) Save.SetScreenShake(on);
        }

        private void ShowLanguage(string language)
        {
            Style(viElement, viOutline, viLabel, language == SaveSettings.LanguageVi);
            Style(enElement, enOutline, enLabel, language == SaveSettings.LanguageEn);
        }

        /// <summary>Ô đang chọn: nút kit cam + viền trắng + chữ rõ; ô còn lại nút xám, chữ nhạt.</summary>
        private static void Style(UiSkinElement element, Outline outline, TMP_Text label, bool selected)
        {
            element.ConfigureButton(selected ? UiButtonStyle.Orange : UiButtonStyle.Gray, UiButtonShape.Large);
            element.Apply(UiSkin.Current);
            if (outline != null) outline.enabled = selected;
            if (label != null) label.color = selected ? Color.white : IdleText;
        }

        private void ShowStageGoal() => goalSwitch.SetIsOn(StageGoalOn, false);

        private void ShowScreenShake() => shakeSwitch.SetIsOn(ScreenShakeOn, false);
    }
}
