using System.Collections.Generic;
using Poinpy.Core;
using Poinpy.Meta;
using Poinpy.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.Editor.Build
{
    /// <summary>
    /// UI của Hub (canvas 1080×1920, match 0.5): top bar, màn Home (tên skin + khung buff), 3 màn con (Gacha, Shop, Tủ đồ),
    /// bottom bar 5 ô, popup (chế độ, cài đặt, xác nhận) và Toast. Mọi khối xếp bằng LayoutGroup/anchor, không toạ độ chồng nhau.
    /// </summary>
    internal static class HubUiBuilder
    {
        // Kích thước dùng chung, cũng là cơ sở của HubLayoutTests (canvas hẹp nhất hỗ trợ ≈ 920px).
        public const float TopBarHeight = 120f;
        public const float BottomBarHeight = 190f;
        public const float SideMargin = 24f;
        public const float TabWidth = 136f;
        public const float PlayWidth = 250f;
        public const float TabSpacing = 8f;

        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        private static readonly Color Plate = new Color(0f, 0f, 0f, 0.55f);
        private static readonly Color ScreenBackground = new Color(0.13f, 0.09f, 0.27f, 1f);

        public static void Build(Transform canvas, IReadOnlyDictionary<string, string> roles, GameObject previewRoot,
            GameBalance balance, SkinCatalog catalog, RarityTheme theme)
        {
            var root = UiFactory.Rect(canvas, "Hub");
            UiFactory.Stretch(root);
            var hub = root.gameObject.AddComponent<HubController>();

            // Nền 3 màn con (đặc, phủ cả tai thỏ); nội dung bên trong vùng an toàn. Home không có nền (thấy bệ 3D phía sau).
            var gacha = HubGachaUiBuilder.Build(root, roles, catalog, theme, balance, out var gachaBack);
            var shop = HubCollectionUiBuilder.BuildShop(root, roles, catalog, theme, balance, out var shopBack);
            var wardrobe = HubCollectionUiBuilder.BuildWardrobe(root, roles, catalog, theme, balance, out var wardrobeBack);
            var tutorial = HubTutorialUiBuilder.Build(root, out var tutorialBack);

            var safe = UiFactory.Rect(root, "SafeArea");
            UiFactory.Stretch(safe);
            safe.gameObject.AddComponent<SafeAreaFitter>();

            var home = BuildHome(safe, balance, catalog, theme);
            var topBar = BuildTopBar(safe, roles);
            var bottomBar = BuildBottomBar(safe, out var tabs);

            var mode = BuildModePopup(root, out var solo, out var coop, out var modeClose);
            var settings = BuildSettingsPopup(root, out var settingsClose, out var replayTutorial);
            var rateTable = HubGachaUiBuilder.BuildRateTable(root);
            EditorSerialized.Set(gacha.GetComponent<GachaScreen>(), "rateTable", rateTable);
            var confirm = BuildConfirmPopup(root);
            var toast = BuildToast(root);

            EditorSerialized.Set(hub, "topBar", topBar);
            EditorSerialized.Set(hub, "bottomBar", bottomBar.gameObject);
            EditorSerialized.Set(hub, "previewRoot", previewRoot);
            EditorSerialized.SetObjects(hub, "screens", new Object[] { home.gameObject, gacha, shop, wardrobe, tutorial });
            EditorSerialized.SetObjects(hub, "backButtons", new Object[] { gachaBack, shopBack, wardrobeBack, tutorialBack });
            EditorSerialized.Set(hub, "gachaTab", tabs[0]);
            EditorSerialized.Set(hub, "shopTab", tabs[1]);
            EditorSerialized.Set(hub, "playButton", tabs[2]);
            EditorSerialized.Set(hub, "wardrobeTab", tabs[3]);
            EditorSerialized.Set(hub, "rankingTab", tabs[4]);
            EditorSerialized.Set(hub, "modePopup", mode);
            EditorSerialized.Set(hub, "soloButton", solo);
            EditorSerialized.Set(hub, "coopButton", coop);
            EditorSerialized.Set(hub, "modeCloseButton", modeClose);
            EditorSerialized.Set(hub, "settingsPopup", settings);
            EditorSerialized.Set(hub, "settingsCloseButton", settingsClose);
            EditorSerialized.Set(hub, "replayTutorialButton", replayTutorial);
            EditorSerialized.Set(hub, "confirmPopup", confirm);
            EditorSerialized.Set(hub, "rateTablePopup", rateTable);
            EditorSerialized.Set(hub, "toast", toast);

            home.gameObject.SetActive(true);
            gacha.SetActive(false);
            shop.SetActive(false);
            wardrobe.SetActive(false);
            tutorial.SetActive(false);
            mode.gameObject.SetActive(false);
            settings.gameObject.SetActive(false);
            confirm.gameObject.SetActive(false);
            toast.gameObject.SetActive(false);
        }

        // ---------- Top bar ----------

        private static HubTopBar BuildTopBar(RectTransform safe, IReadOnlyDictionary<string, string> roles)
        {
            var row = UiFactory.Rect(safe, "TopBar");
            row.anchorMin = new Vector2(0f, 1f);
            row.anchorMax = new Vector2(1f, 1f);
            row.pivot = new Vector2(0.5f, 1f);
            row.offsetMin = new Vector2(SideMargin, -24f - TopBarHeight);
            row.offsetMax = new Vector2(-SideMargin, -24f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            layout.spacing = 14f;
            var bar = row.gameObject.AddComponent<HubTopBar>();

            var coins = BuildCounter(row, "CoinBox", UiFactory.Role(roles, "UI_Icon_Coin"), 300f);
            var badges = BuildCounter(row, "BadgeBox", UiFactory.Role(roles, "UI_Icon_Star"), 260f);

            var spacer = UiFactory.Rect(row, "Spacer");
            var spacerElement = spacer.gameObject.AddComponent<LayoutElement>();
            spacerElement.flexibleWidth = 1f;
            spacerElement.minWidth = 0f;

            var settingsImage = UiFactory.Panel(row, "SettingsButton", Color.white, false);
            settingsImage.sprite = UiFactory.Role(roles, "UI_Icon_Settings");
            settingsImage.preserveAspect = true;
            Size(settingsImage.gameObject, TopBarHeight, TopBarHeight);
            var settingsButton = settingsImage.gameObject.AddComponent<Button>();
            settingsButton.targetGraphic = settingsImage;

            EditorSerialized.Set(bar, "coinsText", coins);
            EditorSerialized.Set(bar, "badgesText", badges);
            EditorSerialized.Set(bar, "settingsButton", settingsButton);

            // Kiểm tra bề rộng: 300 + 260 + 120 + 2×14 + 2×24 = 756 ≪ canvas hẹp nhất ≈ 920.
            var needed = 300f + 260f + TopBarHeight + 28f + 2f * SideMargin;
            if (920f - needed < 100f) Debug.LogError($"[HubUiBuilder] Top bar quá rộng ({needed}px) cho canvas 920px.");
            return bar;
        }

        /// <summary>Ô [icon][số] cố định bề rộng; số tự co khi dài (CoinFormat đã rút gọn 12.5K, 1.2M) nên không đè icon.</summary>
        private static TMP_Text BuildCounter(Transform parent, string name, Sprite icon, float width)
        {
            var box = UiFactory.Panel(parent, name, Plate, true);
            Size(box.gameObject, width, TopBarHeight);
            var iconImage = UiFactory.Panel(box.transform, "Icon", Color.white, false);
            iconImage.sprite = icon;
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;
            UiFactory.Place(iconImage.rectTransform, new Vector2(0f, 0.5f), new Vector2(22f, 0f), Vector2.one * 76f);
            var text = UiFactory.Text(box.transform, "Value", null, 60, Color.white, TextAlignmentOptions.MidlineRight);
            text.text = "0";
            text.enableAutoSizing = true;
            text.fontSizeMax = 60;
            text.fontSizeMin = 30;
            var rt = text.rectTransform;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.offsetMin = new Vector2(110f, 0f); // chừa chỗ icon
            rt.offsetMax = new Vector2(-24f, 0f);
            return text;
        }

        // ---------- Home ----------

        private static RectTransform BuildHome(RectTransform safe, GameBalance balance, SkinCatalog catalog, RarityTheme theme)
        {
            var home = UiFactory.Rect(safe, "Home");
            UiFactory.Stretch(home);

            // Tên + độ hiếm dưới bệ (bệ ở ~37–42% chiều cao màn), khung buff ngay dưới, trên bottom bar.
            var bottom = BottomBarHeight + 24f;
            var buffHeight = 280f; // tối đa 3 dòng (Legendary: coin, lượt, khiên)
            var buffBottom = bottom + 20f;
            var namePlateBottom = buffBottom + buffHeight + 16f;

            var frame = BuildRarityFrame(home, "NamePlate", new Vector2(640f, 140f), out var inner);
            UiFactory.Place((RectTransform)frame.transform, new Vector2(0.5f, 0f), new Vector2(0f, namePlateBottom), new Vector2(640f, 140f));
            var nameText = UiFactory.Text(inner, "Name", null, 62, Color.white);
            nameText.enableAutoSizing = true;
            nameText.fontSizeMax = 62;
            nameText.fontSizeMin = 36;
            UiFactory.Place(nameText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(580f, 76f));
            var rarityText = UiFactory.Text(inner, "Rarity", null, 38, Color.white);
            UiFactory.Place(rarityText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(580f, 48f));

            var panel = BuildBuffPanel(home, "BuffPanel", 44, 64f, new RectOffset(30, 30, 24, 24), 10f);
            UiFactory.Place((RectTransform)panel.transform, new Vector2(0.5f, 0f), new Vector2(0f, buffBottom), new Vector2(640f, buffHeight));

            var info = home.gameObject.AddComponent<HubSkinInfo>();
            EditorSerialized.Set(info, "nameText", nameText);
            EditorSerialized.Set(info, "rarityText", rarityText);
            EditorSerialized.Set(info, "rarityFrame", frame);
            EditorSerialized.Set(info, "buffPanel", panel);
            EditorSerialized.Set(info, "balance", balance);
            EditorSerialized.Set(info, "catalog", catalog);
            EditorSerialized.Set(info, "theme", theme);
            return home;
        }

        /// <summary>Khung buff: nền tối + cột dòng chữ (tối đa 4 loại buff) + dòng "Không có buff". Dùng ở Home và Tủ đồ.</summary>
        public static SkinBuffPanel BuildBuffPanel(Transform parent, string name, int fontSize, float lineHeight, RectOffset padding, float spacing)
        {
            var buffBox = UiFactory.Panel(parent, name, Plate, true);
            var layout = buffBox.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = padding;
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var lines = new TMP_Text[4]; // đủ cho 4 loại buff (Coin, Height, Launch, Shield)
            for (var i = 0; i < lines.Length; i++)
            {
                lines[i] = BuffLine(buffBox.transform, "Line" + i, fontSize, lineHeight);
                lines[i].gameObject.SetActive(false);
            }
            var none = BuffLine(buffBox.transform, "None", fontSize, lineHeight);
            none.color = new Color(1f, 1f, 1f, 0.6f);
            var panel = buffBox.gameObject.AddComponent<SkinBuffPanel>();
            EditorSerialized.SetObjects(panel, "lines", lines);
            EditorSerialized.Set(panel, "noneLine", none);
            return panel;
        }

        private static TMP_Text BuffLine(Transform parent, string name, int fontSize, float lineHeight)
        {
            var text = UiFactory.Text(parent, name, null, fontSize, Color.white);
            text.enableAutoSizing = true;
            text.fontSizeMax = fontSize;
            text.fontSizeMin = Mathf.RoundToInt(fontSize * 0.64f);
            var element = text.gameObject.AddComponent<LayoutElement>();
            element.minHeight = element.preferredHeight = lineHeight;
            return text;
        }

        /// <summary>Khung độ hiếm: Glow (sau) → Frame (viền) → Inner (nền tối, nội dung đặt vào). Dùng chung mọi màn.</summary>
        public static RarityFrame BuildRarityFrame(Transform parent, string name, Vector2 size, out RectTransform inner)
        {
            var root = UiFactory.Rect(parent, name);
            root.sizeDelta = size;
            var glow = UiFactory.Panel(root, "Glow", Color.clear, true);
            UiFactory.Stretch(glow.rectTransform);
            glow.raycastTarget = false;
            var frame = UiFactory.Panel(root, "Frame", Color.white, true);
            UiFactory.Stretch(frame.rectTransform);
            frame.raycastTarget = false;
            var body = UiFactory.Panel(root, "Inner", new Color(0.12f, 0.08f, 0.25f, 1f), true);
            UiFactory.Stretch(body.rectTransform);
            body.rectTransform.offsetMin = new Vector2(6f, 6f);
            body.rectTransform.offsetMax = new Vector2(-6f, -6f);
            body.raycastTarget = false;
            var component = root.gameObject.AddComponent<RarityFrame>();
            EditorSerialized.Set(component, "frame", frame);
            EditorSerialized.Set(component, "glow", glow);
            inner = body.rectTransform;
            return component;
        }

        // ---------- Bottom bar ----------

        private static RectTransform BuildBottomBar(RectTransform safe, out Button[] tabs)
        {
            var row = UiFactory.Rect(safe, "BottomBar");
            row.anchorMin = new Vector2(0f, 0f);
            row.anchorMax = new Vector2(1f, 0f);
            row.pivot = new Vector2(0.5f, 0f);
            row.offsetMin = new Vector2(SideMargin, 24f);
            row.offsetMax = new Vector2(-SideMargin, 24f + BottomBarHeight);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.LowerCenter;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            layout.spacing = TabSpacing;

            // Gacha · Shop · [PLAY] · Tủ đồ · Xếp hạng (Q5). Play to nhất, nằm giữa, cao hơn các ô còn lại.
            tabs = new[]
            {
                Tab(row, "GachaButton", "hub.gacha", UiFactory.Purple, TabWidth, 150f),
                Tab(row, "ShopButton", "hub.shop", UiFactory.Blue, TabWidth, 150f),
                Tab(row, "PlayButton", "hub.play", UiFactory.Orange, PlayWidth, BottomBarHeight),
                Tab(row, "WardrobeButton", "hub.wardrobe", UiFactory.Blue, TabWidth, 150f),
                Tab(row, "RankingButton", "hub.ranking", UiFactory.Purple, TabWidth, 150f),
            };
            tabs[2].GetComponentInChildren<TMP_Text>().fontStyle = FontStyles.Bold;

            var needed = 4f * TabWidth + PlayWidth + 4f * TabSpacing + 2f * SideMargin;
            if (920f - needed < 0f) Debug.LogError($"[HubUiBuilder] Bottom bar quá rộng ({needed}px) cho canvas 920px.");
            return row;
        }

        private static Button Tab(Transform parent, string name, string key, Color color, float width, float height)
        {
            var button = UiFactory.Button(parent, name, key, color, new Vector2(width, height));
            Size(button.gameObject, width, height);
            var label = button.GetComponentInChildren<TMP_Text>();
            label.fontSizeMax = width > 200f ? 56 : 34; // cỡ chữ theo ô; tự co nếu tên dài
            label.fontSizeMin = 22;
            label.fontSize = label.fontSizeMax;
            label.margin = new Vector4(6f, 0f, 6f, 0f);
            return button;
        }

        // ---------- Popup ----------

        private static PopupAnimator BuildModePopup(Transform parent, out Button solo, out Button coop, out Button close)
        {
            var overlay = UiFactory.Panel(parent, "ModePopup", new Color(0f, 0f, 0f, 0.65f), false);
            UiFactory.Stretch(overlay.rectTransform);
            overlay.gameObject.AddComponent<CanvasGroup>();
            var card = UiFactory.Panel(overlay.transform, "Card", UiFactory.Card, true);
            UiFactory.Place(card.rectTransform, Center, Vector2.zero, new Vector2(840f, 900f));

            var buttonSize = new Vector2(660f, 180f);
            var title = UiFactory.Text(card.transform, "Title", "mode.title", 80, Color.white);
            title.rectTransform.sizeDelta = new Vector2(740f, 110f);
            solo = UiFactory.Button(card.transform, "SoloButton", "mode.solo", UiFactory.Orange, buttonSize);
            coop = UiFactory.Button(card.transform, "CoopButton", "mode.coop", UiFactory.Purple, buttonSize);
            var soon = UiFactory.Text(card.transform, "ComingSoon", "mode.coming_soon", 40, new Color(1f, 1f, 1f, 0.75f));
            soon.rectTransform.sizeDelta = new Vector2(600f, 56f);
            close = UiFactory.Button(card.transform, "CloseButton", "common.close", UiFactory.Blue, new Vector2(500f, 130f));
            UiFactory.Stack(card.rectTransform, 36f, 60f, 60f, title.rectTransform, (RectTransform)solo.transform,
                (RectTransform)coop.transform, soon.rectTransform, (RectTransform)close.transform);
            return Animator(overlay.gameObject, card.rectTransform);
        }

        private static PopupAnimator BuildSettingsPopup(Transform parent, out Button close, out Button replayTutorial)
        {
            var overlay = UiFactory.Panel(parent, "SettingsPopup", new Color(0f, 0f, 0f, 0.65f), false);
            UiFactory.Stretch(overlay.rectTransform);
            overlay.gameObject.AddComponent<CanvasGroup>();
            var card = UiFactory.Panel(overlay.transform, "Card", UiFactory.Card, true);
            UiFactory.Place(card.rectTransform, Center, Vector2.zero, new Vector2(900f, 600f));
            const float rowWidth = 800f;

            var title = UiFactory.Text(card.transform, "Title", "hub.settings", 80, Color.white);
            title.rectTransform.sizeDelta = new Vector2(rowWidth, 110f);
            replayTutorial = UiFactory.Button(card.transform, "ReplayTutorialButton", "settings.replay_tutorial", UiFactory.Purple, new Vector2(720f, 130f));

            var music = SliderRow(card.transform, "MusicRow", "settings.music", rowWidth, out var musicSlider);
            var sfx = SliderRow(card.transform, "SfxRow", "settings.sfx", rowWidth, out var sfxSlider);

            var language = Row(card.transform, "LanguageRow", rowWidth, 110f);
            RowLabel(language, "settings.language", 240f);
            var vi = UiFactory.Button(language, "ViButton", "settings.lang_vi", UiFactory.Blue, new Vector2(270f, 100f));
            UiFactory.Place((RectTransform)vi.transform, new Vector2(1f, 0.5f), new Vector2(-290f, 0f), new Vector2(270f, 100f));
            var en = UiFactory.Button(language, "EnButton", "settings.lang_en", UiFactory.Blue, new Vector2(270f, 100f));
            UiFactory.Place((RectTransform)en.transform, new Vector2(1f, 0.5f), Vector2.zero, new Vector2(270f, 100f));
            ((RectTransform)vi.transform).pivot = ((RectTransform)en.transform).pivot = new Vector2(1f, 0.5f);
            var viOutline = AddSelectedOutline(vi);
            var enOutline = AddSelectedOutline(en);

            var goal = Row(card.transform, "StageGoalRow", rowWidth, 110f);
            RowLabel(goal, "settings.show_stage_goal", 520f);
            const float toggleWidth = 240f;
            var goalButton = UiFactory.Button(goal, "StageGoalToggle", "settings.on", UiFactory.Blue, new Vector2(toggleWidth, 100f));
            UiFactory.Place((RectTransform)goalButton.transform, new Vector2(1f, 0.5f), Vector2.zero, new Vector2(toggleWidth, 100f));
            ((RectTransform)goalButton.transform).pivot = new Vector2(1f, 0.5f);
            var knob = UiFactory.Panel(goalButton.transform, "Knob", Color.white, true);
            knob.raycastTarget = false;
            UiFactory.Place(knob.rectTransform, new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(80f, 80f));
            knob.rectTransform.pivot = new Vector2(0f, 0.5f);

            close = UiFactory.Button(card.transform, "CloseButton", "common.close", UiFactory.Blue, new Vector2(500f, 130f));
            UiFactory.Stack(card.rectTransform, 30f, 50f, 50f, title.rectTransform, (RectTransform)replayTutorial.transform,
                music, sfx, language, goal, (RectTransform)close.transform);

            var popup = overlay.gameObject.AddComponent<SettingsPopup>();
            EditorSerialized.Set(popup, "musicSlider", musicSlider);
            EditorSerialized.Set(popup, "sfxSlider", sfxSlider);
            EditorSerialized.Set(popup, "viButton", vi);
            EditorSerialized.Set(popup, "enButton", en);
            EditorSerialized.Set(popup, "viImage", vi.targetGraphic);
            EditorSerialized.Set(popup, "enImage", en.targetGraphic);
            EditorSerialized.Set(popup, "goalButton", goalButton);
            EditorSerialized.Set(popup, "goalImage", goalButton.targetGraphic);
            EditorSerialized.Set(popup, "goalStateText", goalButton.GetComponentInChildren<LocalizedText>());
            EditorSerialized.Set(popup, "goalLabel", goalButton.GetComponentInChildren<TMP_Text>());
            EditorSerialized.Set(popup, "goalKnob", knob.rectTransform);
            EditorSerialized.Set(popup, "viOutline", viOutline);
            EditorSerialized.Set(popup, "enOutline", enOutline);
            EditorSerialized.Set(popup, "viLabel", vi.GetComponentInChildren<TMP_Text>());
            EditorSerialized.Set(popup, "enLabel", en.GetComponentInChildren<TMP_Text>());
            EditorSerialized.Set(popup, "replayButton", replayTutorial);
            return Animator(overlay.gameObject, card.rectTransform);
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

        private static RectTransform Row(Transform parent, string name, float width, float height)
        {
            var row = UiFactory.Rect(parent, name);
            row.sizeDelta = new Vector2(width, height);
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

        private static RectTransform SliderRow(Transform parent, string name, string key, float width, out Slider slider)
        {
            var row = Row(parent, name, width, 100f);
            RowLabel(row, key, 260f);
            slider = BuildSlider(row, "Slider", new Vector2(width - 300f, 70f));
            UiFactory.Place((RectTransform)slider.transform, new Vector2(1f, 0.5f), Vector2.zero, new Vector2(width - 300f, 70f));
            ((RectTransform)slider.transform).pivot = new Vector2(1f, 0.5f);
            return row;
        }

        private const float SliderHandleSize = 44f;

        /// <summary>Slider 0–1: nền tối + thanh cam + núm tròn trắng 44px; cả ô cao 70px nhận chạm để dễ kéo.</summary>
        private static Slider BuildSlider(Transform parent, string name, Vector2 size)
        {
            var root = UiFactory.Panel(parent, name, Color.clear, false); // vùng chạm cả ô
            root.rectTransform.sizeDelta = size;
            var slider = root.gameObject.AddComponent<Slider>();

            var background = UiFactory.Panel(root.transform, "Background", new Color(0.08f, 0.05f, 0.18f, 1f), true);
            background.rectTransform.anchorMin = new Vector2(0f, 0.3f);
            background.rectTransform.anchorMax = new Vector2(1f, 0.7f);
            background.rectTransform.offsetMin = background.rectTransform.offsetMax = Vector2.zero;

            var fillArea = UiFactory.Rect(root.transform, "Fill Area");
            fillArea.anchorMin = new Vector2(0f, 0.3f);
            fillArea.anchorMax = new Vector2(1f, 0.7f);
            fillArea.offsetMin = Vector2.zero;
            fillArea.offsetMax = new Vector2(-SliderHandleSize * 0.5f, 0f);
            var fill = UiFactory.Panel(fillArea, "Fill", UiFactory.Orange, true);
            fill.raycastTarget = false;
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;

            var handleArea = UiFactory.Rect(root.transform, "Handle Slide Area");
            // Slider kéo giãn núm theo chiều dọc vùng trượt: vùng này cao đúng bằng núm, căn giữa thanh (ô chạm 70px vẫn là root).
            handleArea.anchorMin = new Vector2(0f, 0.5f);
            handleArea.anchorMax = new Vector2(1f, 0.5f);
            handleArea.pivot = new Vector2(0.5f, 0.5f);
            handleArea.sizeDelta = new Vector2(-SliderHandleSize, SliderHandleSize);
            handleArea.anchoredPosition = Vector2.zero;
            var handle = UiFactory.Panel(handleArea, "Handle", Color.white, true);
            handle.rectTransform.sizeDelta = new Vector2(SliderHandleSize, 0f);

            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.value = 1f;
            return slider;
        }

        internal static ConfirmPopup BuildConfirmPopup(Transform parent)
        {
            var overlay = UiFactory.Panel(parent, "ConfirmPopup", new Color(0f, 0f, 0f, ConfirmPopup.OverlayAlpha), false);
            UiFactory.Stretch(overlay.rectTransform);
            overlay.gameObject.AddComponent<CanvasGroup>();
            var card = UiFactory.Panel(overlay.transform, "Card", UiFactory.Card, true);
            UiFactory.Place(card.rectTransform, Center, Vector2.zero, new Vector2(840f, 600f));

            var message = UiFactory.Text(card.transform, "Message", null, 54, Color.white);
            message.enableWordWrapping = true;
            message.rectTransform.sizeDelta = new Vector2(740f, 200f);
            var row = UiFactory.Rect(card.transform, "Buttons");
            row.sizeDelta = new Vector2(740f, 130f);
            var rowLayout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = 40f;
            rowLayout.childAlignment = TextAnchor.MiddleCenter;
            rowLayout.childControlWidth = rowLayout.childControlHeight = false;
            rowLayout.childForceExpandWidth = rowLayout.childForceExpandHeight = false;
            var yes = UiFactory.Button(row, "YesButton", "common.yes", UiFactory.Orange, new Vector2(350f, 130f));
            var no = UiFactory.Button(row, "NoButton", "common.no", UiFactory.Blue, new Vector2(350f, 130f));
            UiFactory.Stack(card.rectTransform, 60f, 70f, 60f, message.rectTransform, row);

            var animator = Animator(overlay.gameObject, card.rectTransform);
            var confirm = overlay.gameObject.AddComponent<ConfirmPopup>();
            EditorSerialized.Set(confirm, "message", message);
            EditorSerialized.Set(confirm, "yesButton", yes);
            EditorSerialized.Set(confirm, "noButton", no);
            return confirm;
        }

        private static Toast BuildToast(Transform parent)
        {
            var plate = UiFactory.Panel(parent, "Toast", new Color(0f, 0f, 0f, 0.82f), true);
            plate.raycastTarget = false;
            // Trên bottom bar (24 + 190 + khe), ở giữa ngang.
            UiFactory.Place(plate.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, BottomBarHeight + 24f + 40f), new Vector2(680f, 100f));
            plate.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            var label = UiFactory.Text(plate.transform, "Label", null, 46, Color.white);
            label.enableAutoSizing = true;
            label.fontSizeMax = 46;
            label.fontSizeMin = 28;
            UiFactory.Stretch(label.rectTransform);
            label.margin = new Vector4(24f, 0f, 24f, 0f);
            var toast = plate.gameObject.AddComponent<Toast>();
            EditorSerialized.Set(toast, "label", label);
            return toast;
        }

        private static PopupAnimator Animator(GameObject overlay, RectTransform content)
        {
            var animator = overlay.AddComponent<PopupAnimator>();
            EditorSerialized.Set(animator, "content", content);
            return animator;
        }

        private static void Size(GameObject go, float width, float height)
        {
            var element = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            element.minWidth = element.preferredWidth = width;
            element.minHeight = element.preferredHeight = height;
        }
    }
}
