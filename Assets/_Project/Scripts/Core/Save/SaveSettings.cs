using System;

namespace Poinpy.Core
{
    /// <summary>Cài đặt người chơi (GDD §8): âm lượng, ngôn ngữ, chất lượng đồ hoạ.</summary>
    [Serializable]
    public class SaveSettings
    {
        public const string LanguageVi = "vi";
        public const string LanguageEn = "en";

        public float musicVolume = 1f;
        public float sfxVolume = 1f;
        public string language = LanguageVi;
        public int graphicsQuality = 2;
    }
}
