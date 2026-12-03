using System;
using UnityEngine;

namespace Poinpy.Core
{
    /// <summary>
    /// Service toàn cục giữ <see cref="SaveData"/> trong bộ nhớ và ghi xuống đĩa qua <see cref="SaveStore"/>.
    /// Được <see cref="Bootstrap"/> tạo ở scene Boot (DontDestroyOnLoad theo Bootstrap).
    /// </summary>
    public class SaveSystem : MonoBehaviour
    {
        public static SaveSystem Instance { get; private set; }

        private SaveStore store;

        public SaveData Data { get; private set; }

        /// <summary>Phát sau mỗi lần dữ liệu đổi và đã ghi (HUD/Hub cập nhật coin).</summary>
        public event Action Changed;

        public static SaveSystem Create(GameObject host, string defaultSkinId)
        {
            var system = host.AddComponent<SaveSystem>();
            system.Init(new SaveStore(Application.persistentDataPath, new UnityPrefs(), defaultSkinId));
            return system;
        }

        /// <summary>Tách ra để test/tool có thể inject store riêng.</summary>
        public void Init(SaveStore saveStore)
        {
            store = saveStore;
            Data = store.Load();
            Instance = this;
        }

        public void AddCoins(int amount)
        {
            if (amount <= 0) return;
            Data.coins = (int)Math.Min((long)Data.coins + amount, int.MaxValue);
            Commit();
        }

        public bool TrySpendCoins(int amount)
        {
            if (amount < 0 || Data.coins < amount) return false;
            Data.coins -= amount;
            Commit();
            return true;
        }

        public void SetFtueCompleted(bool completed)
        {
            Data.ftueCompleted = completed;
            Commit();
        }

        /// <summary>Gọi sau khi sửa trực tiếp <see cref="Data"/>.</summary>
        public void Commit()
        {
            try
            {
                store.Save(Data);
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveSystem] Ghi save thất bại: {e}");
            }
            Changed?.Invoke();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && Data != null) Commit();
        }

        private void OnApplicationQuit()
        {
            if (Data != null) Commit();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
