using Poinpy.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    /// <summary>
    /// Router của scene Hub: <see cref="HubScreen.Home"/> | Gacha | Shop | Wardrobe | Tutorial (một màn một lúc, bottom bar chỉ ở Home).
    /// Back/Esc đóng lớp trên cùng trước (xác nhận → cài đặt → chọn chế độ) rồi mới về Home.
    /// </summary>
    public class HubController : MonoBehaviour
    {
        [Header("Khung chung")]
        [SerializeField] private HubTopBar topBar;
        [SerializeField] private GameObject bottomBar;
        [SerializeField] private GameObject previewRoot;
        [Tooltip("Home, Gacha, Shop, Wardrobe, Tutorial, Ranking – đúng thứ tự enum HubScreen.")]
        [SerializeField] private GameObject[] screens;
        [SerializeField] private Button[] backButtons;

        [Header("Bottom bar")]
        [SerializeField] private Button gachaTab;
        [SerializeField] private Button shopTab;
        [SerializeField] private Button playButton;
        [SerializeField] private Button wardrobeTab;
        [SerializeField] private Button rankingTab;
        [Tooltip("Chấm đỏ trên ô Xếp hạng khi có thành tựu đã đạt mà chưa nhận thưởng (7i).")]
        [SerializeField] private GameObject rankingDot;

        [Header("Popup")]
        [SerializeField] private PopupAnimator modePopup;
        [SerializeField] private Button soloButton;
        [SerializeField] private Button coopButton;
        [SerializeField] private Button modeCloseButton;
        [Header("Co-op 1 máy – skin Người chơi 2 (Q10)")]
        [SerializeField] private Button p2PrevButton;
        [SerializeField] private Button p2NextButton;
        [SerializeField] private TMPro.TMP_Text p2SkinName;
        [SerializeField] private PopupAnimator settingsPopup;
        [SerializeField] private Button settingsCloseButton;
        [Tooltip("Xem lại hướng dẫn (trong Cài đặt) mở màn Tutorial Hub.")]
        [SerializeField] private Button replayTutorialButton;
        [SerializeField] private ConfirmPopup confirmPopup;
        [SerializeField] private RateTablePopup rateTablePopup;
        [SerializeField] private Toast toast;

        private string p2SkinId;

        public static HubController Current { get; private set; }

        public HubScreen CurrentScreen { get; private set; } = HubScreen.Home;
        public ConfirmPopup Confirm => confirmPopup;
        public HubTopBar TopBar => topBar;
        /// <summary>Khoá Back/Esc/đổi màn (Gacha đang chạy hoạt cảnh): HandleBack không làm gì.</summary>
        public bool BackLocked { get; set; }
        public Toast Toast => toast;
        public bool IsModePopupOpen => modePopup.IsOpen;
        public bool IsSettingsOpen => settingsPopup.IsOpen;
        public bool RankingDotVisible => rankingDot != null && rankingDot.activeSelf;

        private void OnEnable()
        {
            RefreshRankingDot();
            if (SaveSystem.Instance != null) SaveSystem.Instance.Changed += RefreshRankingDot;
        }

        private void OnDisable()
        {
            if (SaveSystem.Instance != null) SaveSystem.Instance.Changed -= RefreshRankingDot;
        }

        /// <summary>Chấm đỏ ở ô Xếp hạng: còn thành tựu đã đạt chưa nhận thưởng.</summary>
        private void RefreshRankingDot()
        {
            if (rankingDot == null) return;
            var data = SaveSystem.Instance != null ? SaveSystem.Instance.Data : null;
            rankingDot.SetActive(data != null && Meta.AchievementTracker.ClaimableCount(data, Meta.AchievementTable.Current) > 0);
        }

        private void Awake()
        {
            Current = this;
            gachaTab.onClick.AddListener(() => Show(HubScreen.Gacha));
            shopTab.onClick.AddListener(() => Show(HubScreen.Shop));
            wardrobeTab.onClick.AddListener(() => Show(HubScreen.Wardrobe));
            rankingTab.onClick.AddListener(() => Show(HubScreen.Ranking));
            playButton.onClick.AddListener(modePopup.Open);
            modeCloseButton.onClick.AddListener(modePopup.Close);
            soloButton.onClick.AddListener(StartSolo);
            coopButton.onClick.AddListener(StartCoop);
            p2PrevButton.onClick.AddListener(() => StepP2Skin(-1));
            p2NextButton.onClick.AddListener(() => StepP2Skin(1));
            CoopLaunchIntent.Clear(); // về Hub = hết phiên co-op; Hub luôn dọc
            Screen.orientation = ScreenOrientation.Portrait;
            topBar.SettingsButton.onClick.AddListener(settingsPopup.Open);
            settingsCloseButton.onClick.AddListener(settingsPopup.Close);
            replayTutorialButton.onClick.AddListener(OpenTutorialHub);
            foreach (var back in backButtons) back.onClick.AddListener(() => Show(HubScreen.Home));

            var data = SaveSystem.Instance != null ? SaveSystem.Instance.Data : null;
            p2SkinId = data != null ? data.equippedSkin : null;
            RefreshP2Skin();
            modePopup.Close();
            settingsPopup.Close();
            confirmPopup.Close();
            if (rateTablePopup != null) rateTablePopup.Close();
            toast.gameObject.SetActive(false);
            Show(HubScreen.Home);
            if (HubLaunchIntent.ConsumeTutorialHub()) Show(HubScreen.Tutorial); // quay về từ bài luyện tập
        }

        private void OpenTutorialHub()
        {
            settingsPopup.Close();
            Show(HubScreen.Tutorial);
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) HandleBack();
        }

        public void Show(HubScreen screen)
        {
            if (BackLocked && screen != CurrentScreen) return;
            CurrentScreen = screen;
            for (var i = 0; i < screens.Length; i++) screens[i].SetActive(i == (int)screen);
            var home = screen == HubScreen.Home;
            bottomBar.SetActive(home);
            if (previewRoot != null) previewRoot.SetActive(home);
        }

        /// <summary>Back/Esc: đóng lớp trên cùng; không còn lớp nào thì từ màn con về Home. Trả về true nếu đã làm gì đó.</summary>
        public bool HandleBack()
        {
            if (BackLocked) return true; // đang chạy hoạt cảnh Gacha
            if (confirmPopup.IsOpen) { confirmPopup.Close(); return true; }
            if (rateTablePopup != null && rateTablePopup.IsOpen) { rateTablePopup.Close(); return true; }
            if (settingsPopup.IsOpen) { settingsPopup.Close(); return true; }
            if (modePopup.IsOpen) { modePopup.Close(); return true; }
            if (CurrentScreen != HubScreen.Home) { Show(HubScreen.Home); return true; }
            return false;
        }

        private void StepP2Skin(int step)
        {
            var data = SaveSystem.Instance != null ? SaveSystem.Instance.Data : null;
            if (data == null) return;
            p2SkinId = Meta.SkinCycler.Step(data.ownedSkins, p2SkinId, step);
            RefreshP2Skin();
        }

        private void RefreshP2Skin()
        {
            if (p2SkinName == null) return;
            var skin = Bootstrap.SkinCatalog != null && !string.IsNullOrEmpty(p2SkinId) ? Bootstrap.SkinCatalog.Find(p2SkinId) : null;
            p2SkinName.text = skin != null ? Localization.Get(skin.nameKey) : string.Empty;
        }

        private void StartCoop()
        {
            coopButton.interactable = false;
            CoopLaunchIntent.Begin(p2SkinId);
            Run.RunLauncher.Begin(Bootstrap.Balance);
            if (!SceneLoader.Load(SceneId.CoopGame))
            {
                Run.RunLauncher.Clear();
                CoopLaunchIntent.Clear();
                coopButton.interactable = true;
            }
        }

        private void StartSolo()
        {
            CoopLaunchIntent.Clear();
            soloButton.interactable = false; // chặn bấm đúp khi đang load
            Run.RunLauncher.Begin(Bootstrap.Balance); // chọn biome theo #28, ghi lastBiomeIndex
            if (!SceneLoader.Load(SceneId.Game))
            {
                Run.RunLauncher.Clear();
                soloButton.interactable = true;
            }
        }
    }
}
