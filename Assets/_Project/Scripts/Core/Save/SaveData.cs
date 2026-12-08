using System;
using System.Collections.Generic;

namespace Poinpy.Core
{
    /// <summary>
    /// Dữ liệu lưu của người chơi (GDD §10 #27). <c>version</c> mặc định 0 để file thiếu trường
    /// được nhận ra là bản cũ; <see cref="CreateDefault"/> mới đặt <see cref="CurrentVersion"/>.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        public const int CurrentVersion = 2;
        public const string DefaultSkinId = "Classic_Cat";

        public int version;
        public int coins;
        public int badges;
        public List<string> ownedSkins = new List<string>();
        public string equippedSkin;
        /// <summary>Số biome đã mở theo thứ tự (Khu Vườn = 1) – GDD §3 mở tuần tự.</summary>
        public int unlockedBiomeCount = 1;
        /// <summary>Biome của run liền trước (#28), -1 = chưa có.</summary>
        public int lastBiomeIndex = -1;
        /// <summary>Số lượt Gacha kể từ Legendary gần nhất (#26).</summary>
        public int gachaPity;
        public bool ftueCompleted;
        public SaveSettings settings = new SaveSettings();

        public static SaveData CreateDefault(string defaultSkinId = DefaultSkinId)
        {
            var data = new SaveData { version = CurrentVersion };
            data.ownedSkins.Add(defaultSkinId);
            data.equippedSkin = defaultSkinId;
            return data;
        }
    }
}
