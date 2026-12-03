using System.Collections.Generic;
using Poinpy.Core;
using Poinpy.Editor.Art;
using Poinpy.Editor.Setup;
using Poinpy.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.Editor.Build
{
    /// <summary>
    /// Menu <c>Poinpy/Build/Hub Scene</c>: dựng <c>Hub.unity</c> tối thiểu (ghi đè): Fruit Coin, nút Cài đặt (chưa có nội dung),
    /// Poinpy đang mặc chạy Idle, nút Play → popup chọn chế độ (1 người chơi → Game, 2 người chơi khoá "Sắp ra mắt").
    /// </summary>
    public static class HubSceneBuilder
    {
        private static readonly Color SkyColor = new Color(0.45f, 0.75f, 0.95f);
        private static readonly Color PedestalColor = new Color(0.55f, 0.38f, 0.25f);
        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        [MenuItem("Poinpy/Build/Hub Scene", priority = 23)]
        private static void Menu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var path = SceneLoader.GetScenePath(SceneId.Hub);
            if (!EditorUtility.DisplayDialog("Poinpy – Build Hub Scene", $"Sẽ ghi đè {path}.", "Ghi đè", "Huỷ")) return;

            Build();
            Debug.Log($"[Poinpy] Đã dựng {path}. Mở scene và bấm Play (hoặc Poinpy/Play From Boot).");
        }

        public static void Build()
        {
            if (!GameplayPrefabBuilder.AllExist()) GameplayPrefabBuilder.BuildAll();

            var balance = AssetDatabase.LoadAssetAtPath<GameBalance>(GameBalance.AssetPath)
                          ?? ProjectSetupMenu.CreateOrGetGameBalance();
            var roles = SpriteRoles.LoadPaths();
            AnimationGenerator.EnsureFolder(SceneLoader.ScenesFolder);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ProjectSetupMenu.CreateCamera(SkyColor, balance.cameraOrthoSize);

            BuildPreview(balance);
            UiFactory.EnsureEventSystem();
            var canvas = UiFactory.CreateCanvas("HubUI", 10);
            BuildUi(canvas.transform, roles);

            EditorSceneManager.SaveScene(scene, SceneLoader.GetScenePath(SceneId.Hub));
        }

        // ---------- Poinpy đang mặc ----------

        private static void BuildPreview(GameBalance balance)
        {
            var pedestal = new GameObject("Pedestal");
            pedestal.transform.position = new Vector3(0f, -1.9f, 0f);
            pedestal.transform.localScale = new Vector3(4.5f, 0.9f, 1f);
            var pedestalRenderer = pedestal.AddComponent<SpriteRenderer>();
            pedestalRenderer.sprite = UiFactory.Rounded();
            pedestalRenderer.color = PedestalColor;
            pedestalRenderer.sortingOrder = 5;

            // Transform nằm ở chân nhân vật (pivot Bottom Center, như prefab Player).
            var root = new GameObject("Poinpy");
            root.transform.position = new Vector3(0f, -1.5f, 0f);
            root.transform.localScale = Vector3.one * 3f;
            var sr = root.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 10;
            var animator = root.AddComponent<Animator>();

            var entries = new List<HubSkinPreview.Entry>();
            foreach (var skin in balance.skinRarities)
            {
                var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(AnimationGenerator.Player.OverridePath(skin.skinId));
                if (controller == null)
                {
                    Debug.LogError($"[HubSceneBuilder] Thiếu override Animator cho skin {skin.skinId} – chạy Poinpy/Build/Generate Animations.");
                    continue;
                }
                entries.Add(new HubSkinPreview.Entry
                {
                    skinId = skin.skinId,
                    controller = controller,
                    idleSprite = GameplayPrefabBuilder.IdleSprite(skin.skinId),
                });
            }

            var preview = root.AddComponent<HubSkinPreview>();
            EditorSerialized.Set(preview, "spriteRenderer", sr);
            EditorSerialized.Set(preview, "animator", animator);
            var so = new SerializedObject(preview);
            var list = so.FindProperty("skins");
            list.arraySize = entries.Count;
            for (var i = 0; i < entries.Count; i++)
            {
                var item = list.GetArrayElementAtIndex(i);
                item.FindPropertyRelative("skinId").stringValue = entries[i].skinId;
                item.FindPropertyRelative("controller").objectReferenceValue = entries[i].controller;
                item.FindPropertyRelative("idleSprite").objectReferenceValue = entries[i].idleSprite;
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            // Xem trước khi chưa Play: hiện Idle của skin gốc.
            sr.sprite = GameplayPrefabBuilder.IdleSprite(balance.defaultSkinId);
            animator.runtimeAnimatorController = entries.Count > 0 ? entries[0].controller : null;
        }

        // ---------- UI ----------

        private static void BuildUi(Transform parent, IReadOnlyDictionary<string, string> roles)
        {
            var root = UiFactory.Rect(parent, "Hub");
            UiFactory.Stretch(root);
            var hub = root.gameObject.AddComponent<HubController>();

            // Thanh trên: Fruit Coin (trái) + Cài đặt (phải).
            var coinBox = UiFactory.Panel(root, "CoinBox", UiFactory.Dim, true);
            UiFactory.Place(coinBox.rectTransform, new Vector2(0f, 1f), new Vector2(30f, -30f), new Vector2(380f, 120f));
            var coinIcon = UiFactory.Panel(coinBox.transform, "CoinIcon", Color.white, false);
            coinIcon.sprite = UiFactory.Role(roles, "UI_Icon_Coin");
            coinIcon.preserveAspect = true;
            UiFactory.Place(coinIcon.rectTransform, new Vector2(0f, 0.5f), new Vector2(25f, 0f), Vector2.one * 90f);
            var coins = UiFactory.Text(coinBox.transform, "CoinsText", null, 70, Color.white, TextAlignmentOptions.MidlineRight);
            coins.text = "0";
            UiFactory.Place(coins.rectTransform, new Vector2(1f, 0.5f), new Vector2(-30f, 0f), new Vector2(240f, 100f));

            var settingsImage = UiFactory.Panel(root, "SettingsButton", Color.white, false);
            settingsImage.sprite = UiFactory.Role(roles, "UI_Icon_Settings");
            settingsImage.preserveAspect = true;
            UiFactory.Place(settingsImage.rectTransform, new Vector2(1f, 1f), new Vector2(-30f, -30f), Vector2.one * 130f);
            var settingsButton = settingsImage.gameObject.AddComponent<Button>();
            settingsButton.targetGraphic = settingsImage;

            // Nút Play lớn.
            var playSize = new Vector2(760f, 230f);
            var play = UiFactory.Button(root, "PlayButton", "hub.play", UiFactory.Orange, playSize, UiFactory.Role(roles, "UI_Icon_Play"));
            UiFactory.Place((RectTransform)play.transform, new Vector2(0.5f, 0f), new Vector2(0f, 230f), playSize);

            // Popup chọn chế độ.
            var overlay = UiFactory.Panel(root, "ModePopup", new Color(0f, 0f, 0f, 0.6f), false);
            UiFactory.Stretch(overlay.rectTransform);
            var card = UiFactory.Panel(overlay.transform, "Card", UiFactory.Card, true);
            UiFactory.Place(card.rectTransform, Center, Vector2.zero, new Vector2(840f, 900f));
            var title = UiFactory.Text(card.transform, "Title", "mode.title", 80, Color.white);
            UiFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(740f, 110f));

            var buttonSize = new Vector2(660f, 190f);
            var solo = UiFactory.Button(card.transform, "SoloButton", "mode.solo", UiFactory.Orange, buttonSize);
            UiFactory.Place((RectTransform)solo.transform, new Vector2(0.5f, 1f), new Vector2(0f, -300f), buttonSize);

            var coop = UiFactory.Button(card.transform, "CoopButton", "mode.coop", UiFactory.Purple, buttonSize);
            UiFactory.Place((RectTransform)coop.transform, new Vector2(0.5f, 1f), new Vector2(0f, -530f), buttonSize);
            var coopLabel = (RectTransform)coop.transform.Find("Label");
            coopLabel.offsetMin = new Vector2(0f, 60f);
            var soon = UiFactory.Text(coop.transform, "ComingSoon", "mode.coming_soon", 40, new Color(1f, 1f, 1f, 0.85f));
            UiFactory.Place(soon.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 50f), new Vector2(600f, 60f));

            var closeSize = new Vector2(500f, 130f);
            var close = UiFactory.Button(card.transform, "CloseButton", "common.close", UiFactory.Blue, closeSize);
            UiFactory.Place((RectTransform)close.transform, new Vector2(0.5f, 0f), new Vector2(0f, 70f), closeSize);

            EditorSerialized.Set(hub, "coinsText", coins);
            EditorSerialized.Set(hub, "playButton", play);
            EditorSerialized.Set(hub, "settingsButton", settingsButton);
            EditorSerialized.Set(hub, "modePopup", overlay.gameObject);
            EditorSerialized.Set(hub, "soloButton", solo);
            EditorSerialized.Set(hub, "coopButton", coop);
            EditorSerialized.Set(hub, "closeButton", close);
        }
    }
}
