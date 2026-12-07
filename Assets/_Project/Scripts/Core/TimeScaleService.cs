using System;
using UnityEngine;

namespace Poinpy.Core
{
    /// <summary>
    /// Nguồn duy nhất đặt <see cref="Time.timeScale"/>: timeScale = (tạm dừng ? 0 : slow-mo),
    /// <see cref="Time.fixedDeltaTime"/> scale theo để vật lý mượt khi slow-mo (ý từ GameManager cũ).
    /// </summary>
    public static class TimeScaleService
    {
        private static float baseFixedDeltaTime = 0.02f;
        private static float slowMo = 1f;
        private static bool paused;

        public static float SlowMo => slowMo;
        public static bool Paused => paused;

        /// <summary>Tạm dừng bật/tắt (âm thanh nghe để hạ nhạc / dừng SFX gameplay).</summary>
        public static event Action<bool> PausedChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Init()
        {
            baseFixedDeltaTime = Time.fixedDeltaTime > 0f ? Time.fixedDeltaTime : 0.02f;
            slowMo = 1f;
            paused = false;
        }

        public static void SetSlowMo(float scale)
        {
            slowMo = Mathf.Clamp(scale, 0.01f, 1f);
            Apply();
        }

        public static void ClearSlowMo() => SetSlowMo(1f);

        public static void SetPaused(bool value)
        {
            var changed = paused != value;
            paused = value;
            Apply();
            if (changed) PausedChanged?.Invoke(value);
        }

        private static void Apply()
        {
            Time.timeScale = paused ? 0f : slowMo;
            Time.fixedDeltaTime = baseFixedDeltaTime * slowMo;
        }
    }
}
