using Poinpy.Core;
using Poinpy.Core.Debugging;
using Poinpy.Editor.Art;
using Poinpy.Gameplay;
using Poinpy.Run;
using Poinpy.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.Editor.Build
{
    /// <summary>
    /// Menu <c>Poinpy/Build/Game UI</c>: dựng HUD, Pause, Hồi sinh, Game Over, quảng cáo giả và <see cref="GameFlowController"/>
    /// vào <c>Game.unity</c> (idempotent: xoá GameUI/GameFlow cũ rồi dựng lại). Cũng được <see cref="GameSceneBuilder"/> gọi.
    /// </summary>
    public static class GameUiBuilder
    {
        private const string UiRootName = "GameUI";
        private const string FlowRootName = "GameFlow";

        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        private static readonly Vector2 ButtonSize = new Vector2(640f, 150f);

        [MenuItem("Poinpy/Build/Game UI", priority = 22)]
        private static void Menu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ApplyToGameScene();
        }

        /// <summary>Mở Game.unity, ghép UI, lưu. Dùng được từ batchmode (<c>-executeMethod</c>).</summary>
        public static void ApplyToGameScene()
        {
            var path = SceneLoader.GetScenePath(SceneId.Game);
            if (!System.IO.File.Exists(path))
            {
                Debug.LogError($"[GameUiBuilder] Chưa có {path}. Chạy Poinpy/Build/Game Scene trước.");
                return;
            }

            var scene = EditorSceneManager.OpenScene(path);
            AddToActiveScene();
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Poinpy] Đã ghép Game UI vào Game.unity.");
        }

        public static void AddToActiveScene()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == UiRootName || root.name == FlowRootName || root.GetComponent<DevSceneSwitcher>() != null)
                    Object.DestroyImmediate(root); // DevSceneSwitcher (nút debug góc trái) đè lên HUD; Pause có Về sảnh
                else
                {
                    // DevAutoRespawn đã xoá: bỏ component mồ côi; DevStageOverlay (chữ debug) được HUD thay thế.
                    GameObjectUtility.RemoveMonoBehavioursWithMissingScript(root);
                    foreach (var overlay in root.GetComponentsInChildren<DevStageOverlay>(true)) Object.DestroyImmediate(overlay);
                }
            }

            var life = Object.FindObjectOfType<PlayerLife>();
            var respawn = Object.FindObjectOfType<RespawnService>();
            var session = Object.FindObjectOfType<StageSession>();
            if (life == null || respawn == null || session == null)
                throw new System.InvalidOperationException("Game.unity thiếu PlayerLife/RespawnService/StageSession – chạy Poinpy/Build/Game Scene.");

            var roles = SpriteRoles.LoadPaths();
            UiFactory.EnsureEventSystem();
            var canvas = UiFactory.CreateCanvas(UiRootName, 10);
            var uiRoot = canvas.transform;

            var hud = BuildHud(uiRoot, roles);
            BuildFloatingLayer(uiRoot, session);
            var pause = BuildPause(uiRoot, roles);
            var revive = BuildRevive(uiRoot, roles);
            var gameOver = BuildGameOver(uiRoot, roles);
            var adPanel = BuildAdOverlay(uiRoot);

            // FakeRewardedAd chạy coroutine nên không được nằm trên panel (panel tắt khi không xem video).
            var flowGo = new GameObject(FlowRootName);
            var ad = flowGo.AddComponent<FakeRewardedAd>();
            EditorSerialized.Set(ad, "panel", adPanel);
            var flow = flowGo.AddComponent<GameFlowController>();
            EditorSerialized.Set(flow, "life", life);
            EditorSerialized.Set(flow, "respawn", respawn);
            EditorSerialized.Set(flow, "session", session);
            EditorSerialized.Set(flow, "hud", hud);
            EditorSerialized.Set(flow, "pausePanel", pause);
            EditorSerialized.Set(flow, "revivePanel", revive);
            EditorSerialized.Set(flow, "gameOverPanel", gameOver);
            EditorSerialized.Set(flow, "ads", ad);
        }

        // ---------- HUD ----------

        private static HudView BuildHud(Transform parent, System.Collections.Generic.IReadOnlyDictionary<string, string> roles)
        {
            var rt = UiFactory.Rect(parent, "Hud");
            UiFactory.Stretch(rt);
            var hud = rt.gameObject.AddComponent<HudView>();

            // Điểm: giữa trên.
            var scoreLabel = UiFactory.Text(rt, "ScoreLabel", "hud.score", 40, new Color(1f, 1f, 1f, 0.8f));
            UiFactory.Place(scoreLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(400f, 50f));
            var score = UiFactory.Text(rt, "ScoreText", null, 96, Color.white);
            score.text = "0";
            UiFactory.Place(score.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -90f), new Vector2(600f, 120f));

            // Combo dưới điểm, chỉ hiện khi hệ số > 1.
            var combo = UiFactory.Text(rt, "ComboText", null, 64, new Color(1f, 0.55f, 0.85f));
            UiFactory.Place(combo.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -230f), new Vector2(600f, 90f));

            // Coin: trái trên.
            var coinBox = UiFactory.Panel(rt, "CoinBox", UiFactory.Dim, true);
            UiFactory.Place(coinBox.rectTransform, new Vector2(0f, 1f), new Vector2(30f, -30f), new Vector2(300f, 110f));
            var coinIcon = UiFactory.Panel(coinBox.transform, "CoinIcon", Color.white, false);
            coinIcon.sprite = UiFactory.Role(roles, "UI_Icon_Coin");
            coinIcon.preserveAspect = true;
            UiFactory.Place(coinIcon.rectTransform, new Vector2(0f, 0.5f), new Vector2(25f, 0f), Vector2.one * 80f);
            var coins = UiFactory.Text(coinBox.transform, "CoinsText", null, 64, Color.white, TextAlignmentOptions.MidlineRight);
            coins.text = "0";
            UiFactory.Place(coins.rectTransform, new Vector2(1f, 0.5f), new Vector2(-30f, 0f), new Vector2(180f, 100f));

            // Tạm dừng: phải trên (sprite nút có sẵn, không tô màu).
            var pauseImage = UiFactory.Panel(rt, "PauseButton", Color.white, false);
            pauseImage.sprite = UiFactory.Role(roles, "UI_Icon_Pause");
            pauseImage.preserveAspect = true;
            UiFactory.Place(pauseImage.rectTransform, new Vector2(1f, 1f), new Vector2(-30f, -30f), Vector2.one * 130f);
            var pauseButton = pauseImage.gameObject.AddComponent<Button>();
            pauseButton.targetGraphic = pauseImage;

            // Lượt phóng: trái dưới.
            var launchBox = UiFactory.Panel(rt, "LaunchBox", UiFactory.Dim, true);
            UiFactory.Place(launchBox.rectTransform, new Vector2(0f, 0f), new Vector2(30f, 30f), new Vector2(420f, 110f));
            var launchLabel = UiFactory.Text(launchBox.transform, "LaunchLabel", "hud.launches", 36, new Color(1f, 1f, 1f, 0.85f),
                TextAlignmentOptions.MidlineLeft);
            UiFactory.Place(launchLabel.rectTransform, new Vector2(0f, 0.5f), new Vector2(25f, 0f), new Vector2(250f, 80f));
            var launches = UiFactory.Text(launchBox.transform, "LaunchesText", null, 64, Color.white, TextAlignmentOptions.MidlineRight);
            launches.text = "0/0";
            UiFactory.Place(launches.rectTransform, new Vector2(1f, 0.5f), new Vector2(-25f, 0f), new Vector2(140f, 100f));

            EditorSerialized.Set(hud, "scoreText", score);
            EditorSerialized.Set(hud, "coinsText", coins);
            EditorSerialized.Set(hud, "comboText", combo);
            EditorSerialized.Set(hud, "launchesText", launches);
            EditorSerialized.Set(hud, "pauseButton", pauseButton);
            return hud;
        }

        private static void BuildFloatingLayer(Transform parent, StageSession session)
        {
            var layer = UiFactory.Rect(parent, "FloatingLayer");
            UiFactory.Stretch(layer);
            var spawner = layer.gameObject.AddComponent<FloatingTextSpawner>();
            EditorSerialized.Set(spawner, "layer", layer);
            EditorSerialized.Set(spawner, "session", session);
        }

        // ---------- Pause ----------

        private static PausePanel BuildPause(Transform parent, System.Collections.Generic.IReadOnlyDictionary<string, string> roles)
        {
            var overlay = UiFactory.Panel(parent, "PausePanel", new Color(0f, 0f, 0f, 0.6f), false);
            UiFactory.Stretch(overlay.rectTransform);
            var panel = overlay.gameObject.AddComponent<PausePanel>();

            var card = UiFactory.Panel(overlay.transform, "Card", UiFactory.Card, true);
            UiFactory.Place(card.rectTransform, Center, Vector2.zero, new Vector2(820f, 880f));
            var title = UiFactory.Text(card.transform, "Title", "pause.title", 84, Color.white);
            UiFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(700f, 110f));

            var resume = StackedButton(card.transform, "ResumeButton", "pause.resume", UiFactory.Orange, 0, UiFactory.Role(roles, "UI_Icon_Play"));
            var restart = StackedButton(card.transform, "RestartButton", "pause.restart", UiFactory.Purple, 1, null);
            var home = StackedButton(card.transform, "HomeButton", "pause.home", UiFactory.Blue, 2, UiFactory.Role(roles, "UI_Icon_Home"));

            EditorSerialized.Set(panel, "resumeButton", resume);
            EditorSerialized.Set(panel, "restartButton", restart);
            EditorSerialized.Set(panel, "homeButton", home);
            return panel;
        }

        // ---------- Hồi sinh ----------

        private static RevivePanel BuildRevive(Transform parent, System.Collections.Generic.IReadOnlyDictionary<string, string> roles)
        {
            var overlay = UiFactory.Panel(parent, "RevivePanel", new Color(0f, 0f, 0f, 0.6f), false);
            UiFactory.Stretch(overlay.rectTransform);
            var panel = overlay.gameObject.AddComponent<RevivePanel>();

            var message = UiFactory.Text(overlay.transform, "Message", null, 68, Color.white);
            message.enableWordWrapping = true;
            UiFactory.Place(message.rectTransform, Center, new Vector2(0f, 560f), new Vector2(900f, 200f));
            var countdown = UiFactory.Text(overlay.transform, "Countdown", null, 260, new Color(1f, 0.85f, 0.3f));
            UiFactory.Place(countdown.rectTransform, Center, new Vector2(0f, 260f), new Vector2(500f, 320f));

            var revive = UiFactory.Button(overlay.transform, "ReviveButton", "revive.watch", UiFactory.Orange,
                new Vector2(800f, 160f), UiFactory.Role(roles, "UI_Icon_Video"));
            UiFactory.Place((RectTransform)revive.transform, Center, new Vector2(0f, -80f), new Vector2(800f, 160f));
            var restart = UiFactory.Button(overlay.transform, "RestartButton", "revive.restart", UiFactory.Purple, ButtonSize);
            UiFactory.Place((RectTransform)restart.transform, Center, new Vector2(0f, -280f), ButtonSize);
            var home = UiFactory.Button(overlay.transform, "HomeButton", "revive.home", UiFactory.Blue, ButtonSize,
                UiFactory.Role(roles, "UI_Icon_Home"));
            UiFactory.Place((RectTransform)home.transform, Center, new Vector2(0f, -460f), ButtonSize);

            EditorSerialized.Set(panel, "overlay", overlay);
            EditorSerialized.Set(panel, "messageText", message);
            EditorSerialized.Set(panel, "countdownText", countdown);
            EditorSerialized.Set(panel, "reviveButton", revive);
            EditorSerialized.Set(panel, "restartButton", restart);
            EditorSerialized.Set(panel, "homeButton", home);
            return panel;
        }

        // ---------- Game Over ----------

        private static GameOverPanel BuildGameOver(Transform parent, System.Collections.Generic.IReadOnlyDictionary<string, string> roles)
        {
            var overlay = UiFactory.Panel(parent, "GameOverPanel", new Color(0f, 0f, 0f, 0.7f), false);
            UiFactory.Stretch(overlay.rectTransform);
            var panel = overlay.gameObject.AddComponent<GameOverPanel>();

            var card = UiFactory.Panel(overlay.transform, "Card", UiFactory.Card, true);
            UiFactory.Place(card.rectTransform, Center, Vector2.zero, new Vector2(860f, 1000f));
            var title = UiFactory.Text(card.transform, "Title", "gameover.title", 100, new Color(1f, 0.45f, 0.5f));
            UiFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -80f), new Vector2(760f, 130f));
            var score = UiFactory.Text(card.transform, "ScoreText", null, 60, Color.white);
            UiFactory.Place(score.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -280f), new Vector2(800f, 90f));
            var coins = UiFactory.Text(card.transform, "CoinsText", null, 60, new Color(1f, 0.85f, 0.3f));
            UiFactory.Place(coins.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -390f), new Vector2(800f, 90f));

            var restart = UiFactory.Button(card.transform, "RestartButton", "gameover.restart", UiFactory.Orange, ButtonSize,
                UiFactory.Role(roles, "UI_Icon_Play"));
            UiFactory.Place((RectTransform)restart.transform, new Vector2(0.5f, 0f), new Vector2(0f, 330f), ButtonSize);
            var home = UiFactory.Button(card.transform, "HomeButton", "gameover.home", UiFactory.Blue, ButtonSize,
                UiFactory.Role(roles, "UI_Icon_Home"));
            UiFactory.Place((RectTransform)home.transform, new Vector2(0.5f, 0f), new Vector2(0f, 140f), ButtonSize);

            EditorSerialized.Set(panel, "scoreText", score);
            EditorSerialized.Set(panel, "coinsText", coins);
            EditorSerialized.Set(panel, "restartButton", restart);
            EditorSerialized.Set(panel, "homeButton", home);
            return panel;
        }

        // ---------- Quảng cáo giả ----------

        private static GameObject BuildAdOverlay(Transform parent)
        {
            var overlay = UiFactory.Panel(parent, "FakeAdPanel", new Color(0f, 0f, 0f, 0.92f), false);
            UiFactory.Stretch(overlay.rectTransform);
            var text = UiFactory.Text(overlay.transform, "WatchingText", "ad.watching", 80, Color.white);
            UiFactory.Place(text.rectTransform, Center, Vector2.zero, new Vector2(900f, 140f));

            overlay.gameObject.SetActive(false);
            return overlay.gameObject;
        }

        /// <summary>Nút xếp dọc trong thẻ Pause (hàng 0 = trên cùng).</summary>
        private static Button StackedButton(Transform card, string name, string key, Color color, int row, Sprite icon)
        {
            var button = UiFactory.Button(card, name, key, color, ButtonSize, icon);
            UiFactory.Place((RectTransform)button.transform, new Vector2(0.5f, 1f), new Vector2(0f, -280f - row * 190f), ButtonSize);
            return button;
        }
    }
}
