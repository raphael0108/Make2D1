using Poinpy.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.Editor.Build
{
    /// <summary>
    /// Popup Cài đặt dùng chung cho Hub (có "Xem lại hướng dẫn") và menu Tạm dừng trong trận (Q4: ẩn mục đó).
    /// Gồm nhạc, hiệu ứng, ngôn ngữ vi/en, "Hiện mục tiêu ải", "Rung màn hình" và nút Đóng; logic ở <see cref="SettingsPopup"/>.
    /// </summary>
    internal static class SettingsUiBuilder
    {
        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        private const float RowWidth = 800f;
        private const float SliderHandleSize = 44f;

        /// <summary>
        /// Dựng overlay "SettingsPopup" (đã gắn <see cref="SettingsPopup"/> + <see cref="PopupAnimator"/>) dưới <paramref name="parent"/>.
        /// <paramref name="replayTutorial"/> = null khi <paramref name="includeReplayTutorial"/> = false.
        /// </summary>
        public static PopupAnimator Build(Transform parent, bool includeReplayTutorial, out Button close, out Button replayTutorial)
        {
            var overlay = UiFactory.Panel(parent, "SettingsPopup", new Color(0f, 0f, 0f, 0.65f), false);
            UiFactory.Stretch(overlay.rectTransform);
            overlay.gameObject.AddComponent<CanvasGroup>();
            var card = UiFactory.Popup(overlay.transform, "Card");
            UiFactory.Place(card.rectTransform, Center, Vector2.zero, new Vector2(900f, 600f));

            var title = UiFactory.Text(card.transform, "Title", "hub.settings", 80, Color.white);
            title.rectTransform.sizeDelta = new Vector2(RowWidth, 110f);
            replayTutorial = includeReplayTutorial
                ? UiFactory.Button(card.transform, "ReplayTutorialButton", "settings.replay_tutorial", UiFactory.Purple, new Vector2(720f, 130f))
                : null;

            var music = SliderRow(card.transform, "MusicRow", "settings.music", out var musicSlider);
            var sfx = SliderRow(card.transform, "SfxRow", "settings.sfx", out var sfxSlider);

            var language = Row(card.transform, "LanguageRow", 110f);
            RowLabel(language, "settings.language", 240f);
            var vi = UiFactory.Button(language, "ViButton", "settings.lang_vi", UiButtonStyle.Gray, new Vector2(270f, 100f));
            UiFactory.Place((RectTransform)vi.transform, new Vector2(1f, 0.5f), new Vector2(-290f, 0f), new Vector2(270f, 100f));
            var en = UiFactory.Button(language, "EnButton", "settings.lang_en", UiButtonStyle.Gray, new Vector2(270f, 100f));
            UiFactory.Place((RectTransform)en.transform, new Vector2(1f, 0.5f), Vector2.zero, new Vector2(270f, 100f));
            ((RectTransform)vi.transform).pivot = ((RectTransform)en.transform).pivot = new Vector2(1f, 0.5f);
            var viOutline = AddSelectedOutline(vi);
            var enOutline = AddSelectedOutline(en);

            var goal = Row(card.transform, "StageGoalRow", 110f);
            RowLabel(goal, "settings.show_stage_goal", 520f);
            var goalSwitch = UiFactory.Switch(goal, "StageGoalToggle", new Vector2(160f, 80f), true);
            UiFactory.Place(goalSwitch.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(160f, 80f));
            goalSwitch.GetComponent<RectTransform>().pivot = new Vector2(1f, 0.5f);
            EditorSerialized.SetBool(goalSwitch, "autoToggle", false); // SettingsPopup lái trạng thái (Button.onClick), công tắc chỉ hiển thị
            var goalButton = goalSwitch.gameObject.AddComponent<Button>();
            goalButton.targetGraphic = goalSwitch.GetComponent<Image>();
            goalButton.transition = Selectable.Transition.None;

            var shake = Row(card.transform, "ScreenShakeRow", 110f);
            RowLabel(shake, "settings.screen_shake", 520f);
            var shakeSwitch = UiFactory.Switch(shake, "ScreenShakeToggle", new Vector2(160f, 80f), true);
            UiFactory.Place(shakeSwitch.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(160f, 80f));
            shakeSwitch.GetComponent<RectTransform>().pivot = new Vector2(1f, 0.5f);
            EditorSerialized.SetBool(shakeSwitch, "autoToggle", false);
            var shakeButton = shakeSwitch.gameObject.AddComponent<Button>();
            shakeButton.targetGraphic = shakeSwitch.GetComponent<Image>();
            shakeButton.transition = Selectable.Transition.None;

            close = UiFactory.Button(card.transform, "CloseButton", "common.close", UiFactory.Blue, new Vector2(500f, 130f));
            var rows = new System.Collections.Generic.List<RectTransform> { title.rectTransform };
            if (replayTutorial != null) rows.Add((RectTransform)replayTutorial.transform);
            rows.AddRange(new[] { music, sfx, language, goal, shake, (RectTransform)close.transform });
            UiFactory.Stack(card.rectTransform, 30f, 50f, 50f, rows.ToArray());

            var popup = overlay.gameObject.AddComponent<SettingsPopup>();
            EditorSerialized.Set(popup, "musicSlider", musicSlider);
            EditorSerialized.Set(popup, "sfxSlider", sfxSlider);
            EditorSerialized.Set(popup, "viButton", vi);
            EditorSerialized.Set(popup, "enButton", en);
            EditorSerialized.Set(popup, "viElement", vi.GetComponent<UiSkinElement>());
            EditorSerialized.Set(popup, "enElement", en.GetComponent<UiSkinElement>());
            EditorSerialized.Set(popup, "goalButton", goalButton);
            EditorSerialized.Set(popup, "goalSwitch", goalSwitch);
            EditorSerialized.Set(popup, "shakeButton", shakeButton);
            EditorSerialized.Set(popup, "shakeSwitch", shakeSwitch);
            EditorSerialized.Set(popup, "viOutline", viOutline);
            EditorSerialized.Set(popup, "enOutline", enOutline);
            EditorSerialized.Set(popup, "viLabel", vi.GetComponentInChildren<TMP_Text>());
            EditorSerialized.Set(popup, "enLabel", en.GetComponentInChildren<TMP_Text>());
            if (replayTutorial != null) EditorSerialized.Set(popup, "replayButton", replayTutorial);

            var animator = overlay.gameObject.AddComponent<PopupAnimator>();
            EditorSerialized.Set(animator, "content", card.rectTransform);
            return animator;
        }

        /// <summary>Viền trắng cho ô ngôn ngữ đang chọn (SettingsPopup bật/tắt lúc chạy).</summary>
        private static Outline AddSelectedOutline(Button button)
        {
            var outline = button.gameObject.AddComponent<Outline>();
            outline.effectColor = Color.white;
            outline.effectDistance = new Vector2(5f, -5f);
            outline.useGraphicAlpha = false;
            outline.enabled = false;
            return outline;
        }

        private static RectTransform Row(Transform parent, string name, float height)
        {
            var row = UiFactory.Rect(parent, name);
            row.sizeDelta = new Vector2(RowWidth, height);
            return row;
        }

        private static void RowLabel(RectTransform row, string key, float width)
        {
            var label = UiFactory.Text(row, "Label", key, 44, Color.white, TextAlignmentOptions.MidlineLeft);
            label.enableAutoSizing = true;
            label.fontSizeMax = 44;
            label.fontSizeMin = 28;
            label.enableWordWrapping = true;
            UiFactory.Place(label.rectTransform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(width, row.sizeDelta.y));
            label.rectTransform.pivot = new Vector2(0f, 0.5f);
        }

        /// <summary>Slider 0–1 theo UI kit (rãnh + thanh cam + núm tròn 44px); cả ô cao 70px nhận chạm để dễ kéo.</summary>
        private static RectTransform SliderRow(Transform parent, string name, string key, out Slider slider)
        {
            var row = Row(parent, name, 100f);
            RowLabel(row, key, 260f);
            var size = new Vector2(RowWidth - 300f, 70f);
            slider = UiFactory.Slider(row, "Slider", size, SliderHandleSize);
            UiFactory.Place((RectTransform)slider.transform, new Vector2(1f, 0.5f), Vector2.zero, size);
            ((RectTransform)slider.transform).pivot = new Vector2(1f, 0.5f);
            return row;
        }
    }
}
