using Poinpy.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    /// <summary>Hub tối thiểu: Fruit Coin (nghe <see cref="SaveSystem.Changed"/>), nút Play → popup chọn chế độ (2P khoá).</summary>
    public class HubController : MonoBehaviour
    {
        [SerializeField] private TMP_Text coinsText;
        [SerializeField] private Button playButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private GameObject modePopup;
        [SerializeField] private Button soloButton;
        [SerializeField] private Button coopButton;
        [SerializeField] private Button closeButton;

        private void Awake()
        {
            playButton.onClick.AddListener(() => modePopup.SetActive(true));
            closeButton.onClick.AddListener(() => modePopup.SetActive(false));
            soloButton.onClick.AddListener(StartSolo);
            coopButton.interactable = false; // "Sắp ra mắt" – Co-op làm ở Phase 5
            // settingsButton: chưa có nội dung (Phase sau).
            modePopup.SetActive(false);
        }

        private void OnEnable()
        {
            RefreshCoins();
            if (SaveSystem.Instance != null) SaveSystem.Instance.Changed += RefreshCoins;
        }

        private void OnDisable()
        {
            if (SaveSystem.Instance != null) SaveSystem.Instance.Changed -= RefreshCoins;
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape) && modePopup.activeSelf) modePopup.SetActive(false);
        }

        private void RefreshCoins() =>
            coinsText.text = CoinFormat.Short(SaveSystem.Instance != null ? SaveSystem.Instance.Data.coins : 0);

        private void StartSolo()
        {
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
