using System.Collections.Generic;
using Poinpy.Core;
using Poinpy.Meta;
using Poinpy.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.Editor.Build
{
    /// <summary>
    /// Màn Gacha (x1) và bảng tỷ lệ: hàng Back + tiêu đề, hàng pity + nút Tỷ lệ, sân khấu giữa (máy / thẻ + tia sáng Legendary,
    /// nhãn kết quả) và hàng nút đáy dùng chung chỗ cho 3 nhóm (Quay | Bỏ qua | Trang bị ngay + OK). Mọi khối neo theo mép nên
    /// không chồng nhau ở các tỉ lệ dọc.
    /// </summary>
    internal static class HubGachaUiBuilder
    {
        public const float BottomRowHeight = 150f;
        public const float PityHeight = 90f;
        public const float RateWidth = 240f;
        public const float MachineSize = 600f;
        public const float CardSize = 640f;
        public const float StageCenterOffset = 50f;   // thẻ/máy nằm cao hơn tâm sân khấu một chút để chừa chỗ nhãn kết quả phía dưới
        public const int RayCount = 12;
        public const int StarCount = 14;

        private const string MachineFolder = "Assets/Art/Poinpy/Gacha_Shop/Machine/";
        private const string CardBackFolder = "Assets/Art/Poinpy/Gacha_Shop/Card_Back/";

        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        private static readonly Color Plate = new Color(0f, 0f, 0f, 0.55f);
        private static readonly Color Gold = new Color(1f, 0.78f, 0.2f, 1f);

        public static GameObject Build(Transform root, IReadOnlyDictionary<string, string> roles, SkinCatalog catalog,
            RarityTheme theme, GameBalance balance, out Button back)
        {
            var screen = HubCollectionUiBuilder.BuildFrameScreen(root, "GachaScreen", "hub.gacha", out var content, out back);
            var pityTop = HubCollectionUiBuilder.RowTop + HubCollectionUiBuilder.RowHeight + HubCollectionUiBuilder.HeaderGap;

            // --- Hàng pity + Tỷ lệ ---
            var pity = BuildPityBar(content, pityTop);
            var rate = UiFactory.Button(content, "RateButton", "gacha.rates", UiFactory.Blue, new Vector2(RateWidth, PityHeight));
            UiFactory.Place((RectTransform)rate.transform, new Vector2(1f, 1f), new Vector2(-HubUiBuilder.SideMargin, -pityTop),
                new Vector2(RateWidth, PityHeight));
            ((RectTransform)rate.transform).pivot = new Vector2(1f, 1f);

            // --- Hàng nút đáy: 3 nhóm cùng chỗ ---
            var coin = UiFactory.Role(roles, "UI_Icon_Coin");
            var star = UiFactory.Role(roles, "UI_Icon_Star");
            var pullGroup = BottomGroup(content, "PullGroup");
            var pull1 = BuildPullButton(pullGroup, "Pull1Button", "gacha.pull1", UiFactory.Orange, coin);
            var pull10 = BuildPullButton(pullGroup, "Pull10Button", "gacha.pull10", UiFactory.Purple, coin);
            var skipGroup = BottomGroup(content, "SkipGroup");
            var skip = UiFactory.Button(skipGroup, "SkipButton", "gacha.skip", UiFactory.Blue, new Vector2(400f, BottomRowHeight));
            Flexible(skip.gameObject);
            var resultGroup = BottomGroup(content, "ResultGroup");
            var equipNow = UiFactory.Button(resultGroup, "GachaEquipNowButton", "wardrobe.equip_now", UiFactory.Orange, new Vector2(400f, BottomRowHeight));
            Flexible(equipNow.gameObject);
            var ok = UiFactory.Button(resultGroup, "OkButton", "common.ok", UiFactory.Blue, new Vector2(400f, BottomRowHeight));
            Flexible(ok.gameObject);

            // --- Sân khấu ---
            var stage = UiFactory.Rect(content, "Stage");
            stage.anchorMin = Vector2.zero;
            stage.anchorMax = Vector2.one;
            stage.offsetMin = new Vector2(0f, 24f + BottomRowHeight + 24f);
            stage.offsetMax = new Vector2(0f, -(pityTop + PityHeight + 56f));

            var machine = BuildMachine(stage);
            var rays = BuildRays(stage, out var raysRoot, out var rayGroup);
            var card = BuildCard(stage, out var shaker);
            var title = UiFactory.Text(stage, "LegendaryTitle", "gacha.legendary", 104, Gold);
            title.fontStyle = FontStyles.Bold;
            title.enableAutoSizing = true;
            title.fontSizeMax = 104;
            title.fontSizeMin = 48;
            UiFactory.Place(title.rectTransform, Center, new Vector2(0f, StageCenterOffset + CardSize * 0.5f + 70f), new Vector2(860f, 130f));
            var stars = new RectTransform[StarCount];
            for (var i = 0; i < StarCount; i++)
            {
                var s = UiFactory.Panel(stage, "Star" + i, Color.white, false);
                s.sprite = star;
                s.preserveAspect = true;
                s.raycastTarget = false;
                UiFactory.Place(s.rectTransform, Center, new Vector2(0f, StageCenterOffset), Vector2.one * 64f);
                stars[i] = s.rectTransform;
            }
            var result = UiFactory.Text(stage, "ResultLabel", null, 76, Color.white);
            result.enableAutoSizing = true;
            result.fontSizeMax = 76;
            result.fontSizeMin = 40;
            result.fontStyle = FontStyles.Bold;
            UiFactory.Place(result.rectTransform, Center, new Vector2(0f, StageCenterOffset - CardSize * 0.5f - 70f), new Vector2(900f, 110f));
            var prompt = UiFactory.Text(stage, "TapPrompt", "gacha.tap_to_flip", 54, new Color(1f, 1f, 1f, 0.9f));
            UiFactory.Place(prompt.rectTransform, Center, new Vector2(0f, StageCenterOffset - CardSize * 0.5f - 70f), new Vector2(900f, 90f));

            // Chớp trắng phủ cả màn (ngoài vùng an toàn); dưới top bar vì top bar nằm cuối cây Hub.
            var flash = UiFactory.Panel(screen.transform, "LegendaryFlash", Color.white, false);
            flash.raycastTarget = false;
            UiFactory.Stretch(flash.rectTransform);

            var fx = rays.gameObject.AddComponent<LegendaryFx>();
            EditorSerialized.Set(fx, "rays", rayGroup);
            EditorSerialized.Set(fx, "raysRoot", raysRoot);
            EditorSerialized.Set(fx, "flash", flash);
            EditorSerialized.Set(fx, "shakeTarget", stage);
            EditorSerialized.SetObjects(fx, "stars", stars);
            EditorSerialized.Set(fx, "title", title);
            flash.gameObject.SetActive(false);
            title.gameObject.SetActive(false);
            foreach (var s in stars) s.gameObject.SetActive(false);
            rays.gameObject.SetActive(true);
            rayGroup.gameObject.SetActive(false);

            var component = screen.AddComponent<GachaScreen>();
            EditorSerialized.Set(component, "machine", machine);
            EditorSerialized.Set(component, "card", card);
            EditorSerialized.Set(component, "legendaryFx", fx);
            EditorSerialized.Set(component, "pityBar", pity);
            EditorSerialized.Set(component, "pull1", pull1);
            EditorSerialized.Set(component, "pull10", pull10);
            EditorSerialized.Set(component, "rateButton", rate);
            EditorSerialized.Set(component, "backButton", back);
            EditorSerialized.Set(component, "pullGroup", pullGroup.gameObject);
            EditorSerialized.Set(component, "skipGroup", skipGroup.gameObject);
            EditorSerialized.Set(component, "resultGroup", resultGroup.gameObject);
            EditorSerialized.Set(component, "skipButton", skip);
            EditorSerialized.Set(component, "equipNowButton", equipNow);
            EditorSerialized.Set(component, "okButton", ok);
            EditorSerialized.Set(component, "resultLabel", result);
            EditorSerialized.Set(component, "tapPrompt", prompt);
            EditorSerialized.Set(component, "balance", balance);
            EditorSerialized.Set(component, "catalog", catalog);
            EditorSerialized.Set(component, "theme", theme);
            // rateTable gán sau (popup dựng ở Hub root).
            card.gameObject.SetActive(false);
            prompt.gameObject.SetActive(false);
            skipGroup.gameObject.SetActive(false);
            resultGroup.gameObject.SetActive(false);
            return screen;
        }

        // ---------- Pity ----------

        private static PityBar BuildPityBar(RectTransform content, float top)
        {
            var root = UiFactory.Panel(content, "PityBar", Plate, true);
            root.raycastTarget = false;
            var rt = root.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(HubUiBuilder.SideMargin, -(top + PityHeight));
            rt.offsetMax = new Vector2(-(HubUiBuilder.SideMargin + RateWidth + 16f), -top);

            var fill = UiFactory.Panel(root.transform, "Fill", new Color(1f, 0.58f, 0.12f, 1f), true);
            fill.raycastTarget = false;
            var frt = fill.rectTransform;
            frt.anchorMin = new Vector2(0f, 0f);
            frt.anchorMax = new Vector2(0.001f, 1f);
            frt.offsetMin = new Vector2(6f, 6f);
            frt.offsetMax = new Vector2(-6f, -6f);

            var label = UiFactory.Text(root.transform, "Label", null, 48, Color.white);
            label.fontStyle = FontStyles.Bold;
            UiFactory.Stretch(label.rectTransform);

            var next = UiFactory.Text(root.transform, "NextLabel", null, 34, Gold);
            next.enableAutoSizing = true;
            next.fontSizeMax = 34;
            next.fontSizeMin = 20;
            var nrt = next.rectTransform;
            nrt.anchorMin = new Vector2(0f, 0f);
            nrt.anchorMax = new Vector2(1f, 0f);
            nrt.pivot = new Vector2(0.5f, 1f);
            nrt.anchoredPosition = new Vector2(0f, -6f);
            nrt.sizeDelta = new Vector2(0f, 46f);

            var bar = root.gameObject.AddComponent<PityBar>();
            EditorSerialized.Set(bar, "fill", frt);
            EditorSerialized.Set(bar, "label", label);
            EditorSerialized.Set(bar, "nextLabel", next);
            next.gameObject.SetActive(false);
            return bar;
        }

        // ---------- Nút đáy ----------

        private static RectTransform BottomGroup(Transform content, string name)
        {
            var rt = UiFactory.Rect(content, name);
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.offsetMin = new Vector2(HubUiBuilder.SideMargin, 24f);
            rt.offsetMax = new Vector2(-HubUiBuilder.SideMargin, 24f + BottomRowHeight);
            var layout = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 24f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = true;
            return rt;
        }

        private static void Flexible(GameObject go)
        {
            var element = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            element.flexibleWidth = 1f;
            element.minHeight = element.preferredHeight = BottomRowHeight;
        }

        /// <summary>Nút quay: nhãn trên, [icon xu + giá] dưới. Mờ + giá đỏ khi thiếu xu (script lo).</summary>
        private static GachaPullButton BuildPullButton(Transform parent, string name, string key, Color color, Sprite coinIcon)
        {
            var image = UiFactory.Panel(parent, name, color, true);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            Flexible(image.gameObject);
            image.gameObject.AddComponent<CanvasGroup>();

            var label = UiFactory.Text(image.transform, "Label", key, 60, Color.white);
            label.fontStyle = FontStyles.Bold;
            label.enableAutoSizing = true;
            label.fontSizeMax = 60;
            label.fontSizeMin = 32;
            var lrt = label.rectTransform;
            lrt.anchorMin = new Vector2(0f, 1f);
            lrt.anchorMax = new Vector2(1f, 1f);
            lrt.pivot = new Vector2(0.5f, 1f);
            lrt.anchoredPosition = new Vector2(0f, -10f);
            lrt.sizeDelta = new Vector2(0f, 74f);
            label.margin = new Vector4(12f, 0f, 12f, 0f);

            var icon = UiFactory.Panel(image.transform, "Icon", Color.white, false);
            icon.sprite = coinIcon;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            UiFactory.Place(icon.rectTransform, new Vector2(0.5f, 0f), new Vector2(-72f, 38f), Vector2.one * 52f);
            var price = UiFactory.Text(image.transform, "Price", null, 52, Color.white);
            price.fontStyle = FontStyles.Bold;
            price.alignment = TextAlignmentOptions.Left;
            UiFactory.Place(price.rectTransform, new Vector2(0.5f, 0f), new Vector2(38f, 38f), new Vector2(190f, 62f));

            var component = image.gameObject.AddComponent<GachaPullButton>();
            EditorSerialized.Set(component, "button", button);
            EditorSerialized.Set(component, "priceText", price);
            return component;
        }

        // ---------- Máy, tia sáng, thẻ ----------

        private static GachaMachineView BuildMachine(Transform stage)
        {
            var frame = UiFactory.Rect(stage, "Machine");
            UiFactory.Place(frame, Center, new Vector2(0f, StageCenterOffset - CardSize * 0.5f + MachineSize * 0.5f),
                new Vector2(MachineSize, MachineSize));
            // Đáy khung = đáy thẻ; sprite máy neo đáy giữa trong khung (xem GachaMachineView).
            var body = UiFactory.Panel(frame, "Body", Color.white, false);
            body.raycastTarget = false;
            body.preserveAspect = true;
            var view = frame.gameObject.AddComponent<GachaMachineView>();
            EditorSerialized.Set(view, "frame", frame);
            EditorSerialized.Set(view, "body", body);
            EditorSerialized.Set(view, "idleSprite", LoadSprite(MachineFolder + "GACHA_Machine_Idle.png"));
            EditorSerialized.Set(view, "shakeSprite", LoadSprite(MachineFolder + "GACHA_Machine_Shake.png"));
            EditorSerialized.Set(view, "spinSprite", LoadSprite(MachineFolder + "GACHA_Machine_Spin.png"));
            return view;
        }

        private static RectTransform BuildRays(Transform stage, out RectTransform raysRoot, out CanvasGroup group)
        {
            var holder = UiFactory.Rect(stage, "LegendaryRays");
            UiFactory.Place(holder, Center, new Vector2(0f, StageCenterOffset), new Vector2(10f, 10f));
            raysRoot = UiFactory.Rect(holder, "Spinner");
            UiFactory.Place(raysRoot, Center, Vector2.zero, new Vector2(10f, 10f));
            group = raysRoot.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            for (var i = 0; i < RayCount; i++)
            {
                var ray = UiFactory.Panel(raysRoot, "Ray" + i, new Color(1f, 0.85f, 0.3f, 0.28f), false);
                ray.raycastTarget = false;
                var rt = ray.rectTransform;
                rt.anchorMin = rt.anchorMax = Center;
                rt.pivot = new Vector2(0.5f, 0f);
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = new Vector2(70f, 620f);
                rt.localRotation = Quaternion.Euler(0f, 0f, i * (360f / RayCount));
            }
            return holder;
        }

        private static GachaCardView BuildCard(Transform stage, out RectTransform shaker)
        {
            var root = UiFactory.Rect(stage, "Card");
            UiFactory.Place(root, Center, new Vector2(0f, StageCenterOffset), new Vector2(CardSize, CardSize));
            shaker = UiFactory.Rect(root, "Shaker");
            UiFactory.Stretch(shaker);

            var glow = UiFactory.Panel(shaker, "Glow", Color.clear, true);
            glow.raycastTarget = false;
            UiFactory.Stretch(glow.rectTransform);

            var face = UiFactory.Panel(shaker, "Face", Color.white, false);
            face.preserveAspect = true;
            UiFactory.Stretch(face.rectTransform);
            var tap = face.gameObject.AddComponent<Button>();
            tap.targetGraphic = face;
            tap.transition = Selectable.Transition.None;

            // Tấm tên: che dải chữ vẽ sẵn ở ~25% đáy frame cuối (Q2) bằng TMP.
            var plate = UiFactory.Panel(shaker, "NamePlate", new Color(0.12f, 0.08f, 0.25f, 1f), true);
            plate.raycastTarget = false;
            var prt = plate.rectTransform;
            prt.anchorMin = new Vector2(0f, 0f);
            prt.anchorMax = new Vector2(1f, 0f);
            prt.pivot = new Vector2(0.5f, 0f);
            prt.offsetMin = new Vector2(10f, 0f);
            prt.offsetMax = new Vector2(-10f, 176f);
            var name = UiFactory.Text(plate.transform, "Name", null, 62, Color.white);
            name.fontStyle = FontStyles.Bold;
            name.enableAutoSizing = true;
            name.fontSizeMax = 62;
            name.fontSizeMin = 32;
            var nrt = name.rectTransform;
            nrt.anchorMin = new Vector2(0f, 0.5f);
            nrt.anchorMax = new Vector2(1f, 1f);
            nrt.offsetMin = new Vector2(12f, 0f);
            nrt.offsetMax = new Vector2(-12f, -8f);
            var rarity = UiFactory.Text(plate.transform, "Rarity", null, 44, Color.white);
            rarity.enableAutoSizing = true;
            rarity.fontSizeMax = 44;
            rarity.fontSizeMin = 26;
            var rrt = rarity.rectTransform;
            rrt.anchorMin = new Vector2(0f, 0f);
            rrt.anchorMax = new Vector2(1f, 0.5f);
            rrt.offsetMin = new Vector2(12f, 10f);
            rrt.offsetMax = new Vector2(-12f, 0f);

            var view = root.gameObject.AddComponent<GachaCardView>();
            EditorSerialized.Set(view, "shaker", shaker);
            EditorSerialized.Set(view, "glow", glow);
            EditorSerialized.Set(view, "face", face);
            EditorSerialized.Set(view, "plate", plate.gameObject);
            EditorSerialized.Set(view, "plateName", name);
            EditorSerialized.Set(view, "plateRarity", rarity);
            EditorSerialized.Set(view, "tapButton", tap);
            var back = new Sprite[3];
            for (var i = 0; i < back.Length; i++) back[i] = LoadSprite(CardBackFolder + $"GACHA_Card_Back_F0{i}.png");
            EditorSerialized.SetSprites(view, "backFrames", back);
            plate.gameObject.SetActive(false);
            return view;
        }

        // ---------- Bảng tỷ lệ ----------

        public static RateTablePopup BuildRateTable(Transform parent)
        {
            var overlay = UiFactory.Panel(parent, "RateTablePopup", new Color(0f, 0f, 0f, ConfirmPopup.OverlayAlpha), false);
            UiFactory.Stretch(overlay.rectTransform);
            overlay.gameObject.AddComponent<CanvasGroup>();
            var card = UiFactory.Panel(overlay.transform, "Card", UiFactory.Card, true);
            UiFactory.Place(card.rectTransform, Center, Vector2.zero, new Vector2(860f, 900f));

            var title = UiFactory.Text(card.transform, "Title", "gacha.rates", 72, Color.white);
            title.rectTransform.sizeDelta = new Vector2(760f, 100f);

            var children = new List<RectTransform> { title.rectTransform };
            var swatches = new Image[4];
            var names = new TMP_Text[4];
            var rates = new TMP_Text[4];
            var skins = new TMP_Text[4];
            for (var i = 0; i < 4; i++)
            {
                var row = UiFactory.Panel(card.transform, "Row" + i, Plate, true);
                row.raycastTarget = false;
                row.rectTransform.sizeDelta = new Vector2(780f, 112f);
                swatches[i] = UiFactory.Panel(row.transform, "Swatch", Color.white, true);
                swatches[i].raycastTarget = false;
                UiFactory.Place(swatches[i].rectTransform, new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(16f, 84f));
                swatches[i].rectTransform.pivot = new Vector2(0f, 0.5f);

                names[i] = RowText(row.transform, "Name", 40, TextAlignmentOptions.Left, 48f, 240f, true);
                rates[i] = RowText(row.transform, "Rate", 40, TextAlignmentOptions.Right, 290f, 110f, true);
                skins[i] = RowText(row.transform, "Skins", 28, TextAlignmentOptions.Left, 418f, 346f, false);
                skins[i].enableWordWrapping = true;
                children.Add(row.rectTransform);
            }
            var guarantee = UiFactory.Text(card.transform, "Guarantee", null, 40, Gold);
            guarantee.enableAutoSizing = true;
            guarantee.fontSizeMax = 40;
            guarantee.fontSizeMin = 24;
            guarantee.rectTransform.sizeDelta = new Vector2(780f, 64f);
            var refund = UiFactory.Text(card.transform, "Refund", null, 34, new Color(1f, 1f, 1f, 0.8f));
            refund.enableAutoSizing = true;
            refund.fontSizeMax = 34;
            refund.fontSizeMin = 22;
            refund.rectTransform.sizeDelta = new Vector2(780f, 54f);
            var close = UiFactory.Button(card.transform, "CloseButton", "common.close", UiFactory.Blue, new Vector2(500f, 120f));
            children.Add(guarantee.rectTransform);
            children.Add(refund.rectTransform);
            children.Add((RectTransform)close.transform);
            UiFactory.Stack(card.rectTransform, 22f, 50f, 50f, children.ToArray());

            var animator = overlay.gameObject.AddComponent<PopupAnimator>();
            EditorSerialized.Set(animator, "content", card.rectTransform);
            var popup = overlay.gameObject.AddComponent<RateTablePopup>();
            EditorSerialized.SetObjects(popup, "rowSwatches", swatches);
            EditorSerialized.SetObjects(popup, "rowNames", names);
            EditorSerialized.SetObjects(popup, "rowRates", rates);
            EditorSerialized.SetObjects(popup, "rowSkins", skins);
            EditorSerialized.Set(popup, "guaranteeText", guarantee);
            EditorSerialized.Set(popup, "refundText", refund);
            EditorSerialized.Set(popup, "closeButton", close);
            overlay.gameObject.SetActive(false);
            return popup;
        }

        private static TMP_Text RowText(Transform row, string name, int size, TextAlignmentOptions align, float x, float width, bool single)
        {
            var text = UiFactory.Text(row, name, null, size, Color.white, align);
            text.enableAutoSizing = true;
            text.fontSizeMax = size;
            text.fontSizeMin = Mathf.RoundToInt(size * 0.55f);
            var rt = text.rectTransform;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(x, 0f);
            rt.sizeDelta = new Vector2(width, 0f);
            if (single) text.fontStyle = FontStyles.Bold;
            return text;
        }

        private static Sprite LoadSprite(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) Debug.LogError($"[HubGachaUiBuilder] Thiếu sprite {path}.");
            return sprite;
        }
    }
}
