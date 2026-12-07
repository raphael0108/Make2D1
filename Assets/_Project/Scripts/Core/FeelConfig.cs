using UnityEngine;

namespace Poinpy.Core
{
    /// <summary>
    /// Số liệu "cảm giác" (juice / âm thanh / cảnh báo UI) – tách khỏi <see cref="GameBalance"/> vì không ảnh hưởng luật chơi (Q18).
    /// Asset: <c>Data/Resources/FeelConfig.asset</c> (menu Poinpy/Build/Feel Config tạo nếu thiếu, không ghi đè giá trị đã chỉnh).
    /// Thiếu asset → <see cref="Current"/> dùng giá trị mặc định ở dưới.
    /// </summary>
    [CreateAssetMenu(menuName = "Poinpy/Feel Config", fileName = "FeelConfig")]
    public class FeelConfig : ScriptableObject
    {
        public const string ResourceName = "FeelConfig";
        public const string AssetPath = "Assets/_Project/Data/Resources/FeelConfig.asset";

        [Header("Đồng hồ Speed Rush – cảnh báo (≤ speedRushWarningSeconds)")]
        [Tooltip("Màu chữ số khi cảnh báo.")]
        public Color timerWarnTextColor = new Color(1f, 0.18f, 0.18f, 1f);
        [Tooltip("Màu nền đỏ đậm của khung khi nhấp nháy (lớp phủ trên Pill).")]
        public Color timerWarnFillColor = new Color(0.62f, 0.04f, 0.06f, 0.95f);
        [Tooltip("Màu viền khung khi nhấp nháy 'sáng'.")]
        public Color timerWarnBorderColor = new Color(1f, 0.25f, 0.2f, 1f);
        [Tooltip("Độ dày viền (px canvas).")]
        public float timerWarnBorderSize = 7f;
        [Tooltip("Số lần nhấp nháy / giây (khung đỏ).")]
        public float timerBlinkHz = 2f;
        [Tooltip("Mỗi giây chữ số 'đập' phóng to tới hệ số này rồi thu về.")]
        public float timerPulseScale = 1.3f;
        public float timerPulseSeconds = 0.3f;

        [Header("Đồng hồ Speed Rush – khẩn cấp (≤ timerUrgentSeconds)")]
        public float timerUrgentSeconds = 3f;
        public float timerUrgentPulseScale = 1.45f;
        public float timerUrgentPulseSeconds = 0.2f;
        public float timerUrgentBlinkHz = 4f;

        [Header("Âm thanh")]
        [Tooltip("Số AudioSource trong pool SFX.")]
        public int sfxPoolSize = 12;
        [Tooltip("Thời gian crossfade nhạc khi đổi bài (giây, thời gian thật).")]
        public float musicCrossfadeSeconds = 1.0f;
        [Tooltip("Khi Tạm dừng/Hồi sinh: nhạc nhân hệ số này (0..1).")]
        [Range(0f, 1f)] public float pausedMusicFactor = 0.35f;
        public float pauseDuckSeconds = 0.25f;
        [Tooltip("Mỗi quả liên tiếp trong combo tăng pitch tiếng ăn quả thêm bấy nhiêu bán cung.")]
        public float comboPitchSemitones = 1f;
        [Tooltip("Trần pitch tiếng ăn quả theo combo (×).")]
        public float comboPitchMax = 2f;

        private static FeelConfig current;

        /// <summary>Config dùng lúc chạy (Resources/FeelConfig); không có asset → bản mặc định trong bộ nhớ. Không bao giờ null.</summary>
        public static FeelConfig Current
        {
            get
            {
                if (current == null) current = Resources.Load<FeelConfig>(ResourceName);
                if (current == null)
                {
                    current = CreateInstance<FeelConfig>();
                    current.hideFlags = HideFlags.HideAndDontSave;
                }
                return current;
            }
        }
    }
}
