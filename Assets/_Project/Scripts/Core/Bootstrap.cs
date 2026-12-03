using UnityEngine;

namespace Poinpy.Core
{
    /// <summary>
    /// Đặt trong scene Boot. Sống suốt game (DontDestroyOnLoad), giữ <see cref="GameBalance"/>,
    /// rồi chuyển sang Hub. Service toàn cục (SaveSystem, Economy, Audio) sẽ được gắn vào đây.
    /// </summary>
    public class Bootstrap : MonoBehaviour
    {
        [SerializeField] private GameBalance balance;
        [SerializeField] private SceneId firstScene = SceneId.Hub;

        public static Bootstrap Instance { get; private set; }
        public static GameBalance Balance => Instance != null ? Instance.balance : null;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            if (balance == null)
                Debug.LogError("[Bootstrap] Chưa gán GameBalance (menu Poinpy/Setup/Build Scenes sẽ gán).", this);

            Instance = this;
            DontDestroyOnLoad(gameObject);

            var save = SaveSystem.Create(gameObject, balance != null ? balance.defaultSkinId : SaveData.DefaultSkinId);
            Localization.SetLanguage(save.Data.settings.language);
        }

        private void Start()
        {
            if (Instance == this)
                SceneLoader.Load(firstScene);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
