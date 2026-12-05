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

        /// <summary>Chụp save để TearDown khôi phục, rồi đặt xu và chỉ sở hữu/mặc skin mặc định.</summary>
        private SaveSystem PrepareSave(int coins)
        {
            var save = SaveSystem.Instance;
            Assert.IsNotNull(save, "Chưa có SaveSystem (Bootstrap).");
            saveSnapshot = JsonUtility.ToJson(save.Data);
            Assert.IsTrue(save.Transact(d =>
            {
                d.coins = coins;
                d.ownedSkins.Clear();
                d.ownedSkins.Add(SaveData.DefaultSkinId);
                d.equippedSkin = SaveData.DefaultSkinId;
                return true;
            }));
            return save;
        }

        private static SkinCardView CardOf(SkinCardView[] cards, string skinId)
        {
            foreach (var c in cards)
                if (c.Skin != null && c.Skin.skinId == skinId) return c;
            Assert.Fail($"Không có ô {skinId}.");
            return null;
        }

        [UnityTest]
        public IEnumerator Shop_BuyPanda_With2000Coins_ConfirmsThenSpendsAndOwns()
        {
            yield return EnterHub();
            var save = PrepareSave(2000);
            ButtonNamed("ShopButton").onClick.Invoke();
            yield return null;
            var shop = Object.FindObjectOfType<ShopScreen>(true);
            var panda = CardOf(shop.Cards, "Panda_Poinpy");
            Assert.AreEqual(8, shop.Cards.Length);
            Assert.IsTrue(panda.PriceVisible, "Chưa sở hữu phải hiện giá.");
            Assert.AreEqual("2000", panda.PriceLabel);
            Assert.Greater(panda.PriceColor.g, 0.9f, "Đủ xu thì giá không đỏ.");
            var classic = CardOf(shop.Cards, SaveData.DefaultSkinId);
            Assert.IsTrue(classic.StatusVisible);
            Assert.AreEqual(Localization.Get("shop.owned"), classic.StatusLabel);

            panda.OnClick.Invoke();
            yield return null;
            Assert.IsTrue(hub.Confirm.IsOpen, "Phải hỏi xác nhận trước khi mua.");
            Assert.AreEqual(2000, save.Data.coins, "Chưa xác nhận thì chưa trừ xu.");
            Assert.IsFalse(SkinInventory.Owns(save.Data, "Panda_Poinpy"));

            ButtonNamed("YesButton").onClick.Invoke();
            yield return null;
            Assert.AreEqual(0, save.Data.coins);
            Assert.IsTrue(SkinInventory.Owns(save.Data, "Panda_Poinpy"));
            Assert.AreEqual(SaveData.DefaultSkinId, save.Data.equippedSkin, "Mua không tự trang bị.");
            Assert.IsTrue(hub.Toast.IsShowing);
            Assert.AreEqual(Localization.Get("shop.bought"), hub.Toast.CurrentText);
            Assert.AreEqual("0", CoinsLabel(), "Top bar phải cập nhật xu ngay.");
            Assert.AreEqual(Localization.Get("shop.owned"), panda.StatusLabel);
            Assert.IsFalse(panda.PriceVisible);
            Assert.IsTrue(shop.EquipNowVisible);

            ButtonNamed("EquipNowButton").onClick.Invoke();
            yield return null;
            Assert.AreEqual("Panda_Poinpy", save.Data.equippedSkin);
            Assert.IsFalse(shop.EquipNowVisible);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Shop_NotEnoughCoins_ToastsAndDoesNotSpend()
        {
            yield return EnterHub();
            var save = PrepareSave(1999);
            ButtonNamed("ShopButton").onClick.Invoke();
            yield return null;
            var shop = Object.FindObjectOfType<ShopScreen>(true);
            var panda = CardOf(shop.Cards, "Panda_Poinpy");
            Assert.Less(panda.PriceColor.g, 0.5f, "Thiếu xu thì giá phải đỏ.");

            panda.OnClick.Invoke();
            yield return null;
            Assert.IsFalse(hub.Confirm.IsOpen, "Thiếu xu không được mở xác nhận.");
            Assert.IsTrue(hub.Toast.IsShowing);
            Assert.AreEqual(Localization.Format("shop.not_enough", 1), hub.Toast.CurrentText);
            Assert.AreEqual(1999, save.Data.coins);
            Assert.IsFalse(SkinInventory.Owns(save.Data, "Panda_Poinpy"));

            CardOf(shop.Cards, SaveData.DefaultSkinId).OnClick.Invoke(); // đã sở hữu: bấm không làm gì
            yield return null;
            Assert.IsFalse(hub.Confirm.IsOpen);
            Assert.AreEqual(1999, save.Data.coins);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Wardrobe_LockedOwnedEquip_UpdatesPedestalAndLabels()
        {
            yield return EnterHub();
            var save = PrepareSave(0);
            Assert.IsTrue(save.Transact(d => { SkinInventory.Grant(d, "Panda_Poinpy"); return true; }));
            ButtonNamed("WardrobeButton").onClick.Invoke();
            yield return null;
            var wardrobe = Object.FindObjectOfType<WardrobeScreen>(true);
            var preview = Object.FindObjectOfType<HubSkinPreview>(true);
            var flipbook = wardrobe.GetComponentInChildren<UiSpriteFlipbook>(true);

            Assert.AreEqual(SaveData.DefaultSkinId, wardrobe.SelectedSkinId, "Mở Tủ đồ phải chọn sẵn skin đang mặc.");
            Assert.IsTrue(CardOf(wardrobe.Cards, "Sakura_Cat").IsLocked, "Chưa sở hữu phải tối + khoá.");
            Assert.IsFalse(CardOf(wardrobe.Cards, "Panda_Poinpy").IsLocked);
            Assert.AreEqual(Localization.Get("wardrobe.equipped"), CardOf(wardrobe.Cards, SaveData.DefaultSkinId).StatusLabel);
            Assert.IsFalse(wardrobe.EquipButtonVisible, "Skin đang mặc: không còn nút Trang bị.");

            CardOf(wardrobe.Cards, "Sakura_Cat").OnClick.Invoke();
            yield return null;
            Assert.AreEqual("Sakura_Cat", wardrobe.SelectedSkinId);
            Assert.IsFalse(wardrobe.EquipButtonVisible, "Chưa sở hữu: không được trang bị.");
            Assert.AreEqual(Localization.Get("wardrobe.locked"), wardrobe.StatusLabel);

            CardOf(wardrobe.Cards, "Panda_Poinpy").OnClick.Invoke();
            yield return null;
            Assert.IsTrue(wardrobe.EquipButtonVisible);
            Assert.IsTrue(CardOf(wardrobe.Cards, "Panda_Poinpy").IsSelected);
            ButtonNamed("EquipButton").onClick.Invoke();
            yield return null;
            Assert.AreEqual("Panda_Poinpy", save.Data.equippedSkin);
            Assert.IsFalse(wardrobe.EquipButtonVisible);
            Assert.AreEqual(Localization.Get("wardrobe.equipped"), wardrobe.StatusLabel);
            Assert.IsTrue(CardOf(wardrobe.Cards, "Panda_Poinpy").StatusVisible);
            Assert.IsFalse(CardOf(wardrobe.Cards, SaveData.DefaultSkinId).StatusVisible);

            Assert.Greater(flipbook.FrameCount, 1, "Preview phải có dải Idle nhiều frame.");
            var seen = new HashSet<int> { flipbook.FrameIndex };
            var until = Time.realtimeSinceStartup + 2f; // Idle 6 fps: frame mới sau ~0.17s thật
            while (Time.realtimeSinceStartup < until && seen.Count < 2)
            {
                yield return null;
                seen.Add(flipbook.FrameIndex);
            }
            Assert.GreaterOrEqual(seen.Count, 2, "Preview không chạy Idle.");

            // Bệ Hub bị ẩn khi ở Tủ đồ; về Home thì hiện đúng skin vừa trang bị.
            Assert.IsTrue(hub.HandleBack());
            yield return null;
            Assert.AreEqual(HubScreen.Home, hub.CurrentScreen);
            Assert.AreEqual("Panda_Poinpy", preview.AppliedSkinId, "Bệ Hub phải đổi theo skin vừa trang bị.");
            AssertNoErrors();
        }

        private static string CoinsLabel() => Object.FindObjectOfType<HubTopBar>(true).CoinsLabel;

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
