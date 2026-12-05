using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Meta;
using Poinpy.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Poinpy.Tests.PlayMode
{
    /// <summary>Router Hub: mở/đóng các màn, Back theo lớp, Toast "Sắp ra mắt", skin đang mặc đổi bệ + khung buff. Fail nếu có Error/Exception.</summary>
    public class HubFlowTests
    {
        private const int MaxWaitFrames = 1800;

        private readonly List<string> errors = new List<string>();
        private HubController hub;
        private string saveSnapshot; // save (thư mục test) trước khi test đổi skin – khôi phục để test khác không dính Golden_King/khiên

        [SetUp]
        public void SetUp()
        {
            errors.Clear();
            LogAssert.ignoreFailingMessages = true;
            Application.logMessageReceived += OnLog;
#if UNITY_EDITOR
            UnityEditor.SessionState.EraseString(Bootstrap.EditorReturnSceneKey);
#endif
        }

        [TearDown]
        public void TearDown()
        {
            if (saveSnapshot != null && SaveSystem.Instance != null)
            {
                var snapshot = saveSnapshot;
                SaveSystem.Instance.Transact(d => { JsonUtility.FromJsonOverwrite(snapshot, d); return true; });
            }
            saveSnapshot = null;
            Application.logMessageReceived -= OnLog;
            LogAssert.ignoreFailingMessages = false;
            Time.timeScale = 1f;
        }

        private void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                errors.Add($"[{type}] {condition}\n{stackTrace}");
        }

        private void AssertNoErrors() => Assert.IsEmpty(errors, "Log lỗi trong lúc chạy:\n" + string.Join("\n---\n", errors));

        private IEnumerator EnterHub()
        {
            for (var i = 0; SceneLoader.IsLoading; i++) // load còn dở từ test trước / từ Boot
            {
                Assert.Less(i, MaxWaitFrames, "SceneLoader kẹt ở trạng thái đang load.");
                yield return null;
            }
            if (Bootstrap.Instance == null) SceneManager.LoadScene(SceneId.Boot.ToString());
            else Assert.IsTrue(SceneLoader.Load(SceneId.Hub), "SceneLoader.Load(Hub) trả về false.");
            for (var i = 0; SceneManager.GetActiveScene().name != SceneId.Hub.ToString() || SceneLoader.IsLoading; i++)
            {
                Assert.Less(i, MaxWaitFrames, "Không vào được scene Hub.");
                yield return null;
            }
            yield return null;
            hub = HubController.Current;
            Assert.IsNotNull(hub, "Hub không có HubController.");
        }

        private static Button ButtonNamed(string name)
        {
            foreach (var b in Object.FindObjectsOfType<Button>(true))
                if (b.name == name) return b;
            Assert.Fail($"Không thấy nút {name} trong Hub.");
            return null;
        }

        [UnityTest]
        public IEnumerator Tabs_OpenAndBack_ThreeScreens_NoErrors()
        {
            yield return EnterHub();
            Assert.AreEqual(HubScreen.Home, hub.CurrentScreen);
            Assert.IsTrue(ButtonNamed("PlayButton").gameObject.activeInHierarchy, "Bottom bar phải hiện ở Home.");

            var tabs = new[] { ("GachaButton", HubScreen.Gacha), ("ShopButton", HubScreen.Shop), ("WardrobeButton", HubScreen.Wardrobe) };
            foreach (var (button, screen) in tabs)
            {
                ButtonNamed(button).onClick.Invoke();
                yield return null;
                Assert.AreEqual(screen, hub.CurrentScreen, $"{button} không mở đúng màn.");
                Assert.IsFalse(ButtonNamed("PlayButton").gameObject.activeInHierarchy, "Bottom bar phải ẩn ở màn con.");

                Assert.IsTrue(hub.HandleBack(), "Back ở màn con phải làm gì đó.");
                yield return null;
                Assert.AreEqual(HubScreen.Home, hub.CurrentScreen, $"Back từ {screen} phải về Home.");
                Assert.IsTrue(ButtonNamed("PlayButton").gameObject.activeInHierarchy);
            }
            Assert.IsFalse(hub.HandleBack(), "Ở Home không còn gì để Back.");
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Back_ClosesPopupsBeforeLeavingScreen()
        {
            yield return EnterHub();
            ButtonNamed("ShopButton").onClick.Invoke();
            yield return null;
            ButtonNamed("SettingsButton").onClick.Invoke();
            yield return null;
            Assert.IsTrue(hub.IsSettingsOpen);

            Assert.IsTrue(hub.HandleBack());
            Assert.IsFalse(hub.IsSettingsOpen, "Back đầu tiên phải đóng popup.");
            Assert.AreEqual(HubScreen.Shop, hub.CurrentScreen, "Popup đóng nhưng vẫn ở màn Shop.");
            Assert.IsTrue(hub.HandleBack());
            Assert.AreEqual(HubScreen.Home, hub.CurrentScreen);

            ButtonNamed("PlayButton").onClick.Invoke();
            yield return null;
            Assert.IsTrue(hub.IsModePopupOpen, "Play phải mở popup chọn chế độ.");
            Assert.IsFalse(ButtonNamed("CoopButton").interactable, "2 người chơi phải khoá.");
            Assert.IsTrue(hub.HandleBack());
            Assert.IsFalse(hub.IsModePopupOpen);

            var confirmed = false;
            hub.Confirm.Show("test?", () => confirmed = true);
            yield return null;
            Assert.IsTrue(hub.Confirm.IsOpen);
            Assert.IsTrue(hub.HandleBack());
            Assert.IsFalse(hub.Confirm.IsOpen);
            Assert.IsFalse(confirmed, "Back không được tính là Có.");
            hub.Confirm.Show("test?", () => confirmed = true);
            ButtonNamed("YesButton").onClick.Invoke();
            Assert.IsTrue(confirmed);
            Assert.IsFalse(hub.Confirm.IsOpen);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Ranking_ShowsComingSoonToast()
        {
            yield return EnterHub();
            ButtonNamed("RankingButton").onClick.Invoke();
            yield return null;
            Assert.IsTrue(hub.Toast.IsShowing);
            Assert.AreEqual(Localization.Get("hub.coming_soon"), hub.Toast.CurrentText);
            Assert.AreEqual(HubScreen.Home, hub.CurrentScreen);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator EquippedSkin_ShowsOnPedestalAndBuffPanel()
        {
            yield return EnterHub();
            var save = SaveSystem.Instance;
            Assert.IsNotNull(save, "Chưa có SaveSystem (Bootstrap).");
            saveSnapshot = JsonUtility.ToJson(save.Data);
            var catalog = Bootstrap.SkinCatalog;
            var preview = Object.FindObjectOfType<HubSkinPreview>();
            var panel = Object.FindObjectOfType<SkinBuffPanel>();
            Assert.IsNotNull(preview);
            Assert.IsNotNull(panel);

            var expected = new Dictionary<string, int> { { "Classic_Cat", 0 }, { "Sakura_Cat", 1 }, { "Galaxy_Cat", 2 }, { "Golden_King", 3 } };
            foreach (var pair in expected)
            {
                Assert.IsTrue(save.Transact(d => { SkinInventory.Grant(d, pair.Key); return true; }));
                Assert.IsTrue(save.TryEquipSkin(catalog, pair.Key), $"Không trang bị được {pair.Key}.");
                yield return null;
                Assert.AreEqual(pair.Key, preview.AppliedSkinId);
                var def = catalog.Find(pair.Key);
                Assert.IsNotNull(def.overrideController, $"{pair.Key}: SkinDefinition thiếu overrideController.");
                Assert.AreEqual(def.overrideController, preview.AppliedController,
                    $"{pair.Key}: sai Animator (base={((AnimatorOverrideController)def.overrideController).runtimeAnimatorController}).");
                Assert.AreEqual(pair.Value, panel.VisibleLines, $"{pair.Key}: số dòng buff.");
            }
            AssertNoErrors();
        }
    }
}
