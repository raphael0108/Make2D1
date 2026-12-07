using System;
using UnityEngine;

namespace Poinpy.Core
{
    /// <summary>
    /// Nguồn duy nhất đặt <see cref="Time.timeScale"/>: timeScale = (tạm dừng ? 0 : slow-mo),
    /// <see cref="Time.fixedDeltaTime"/> scale theo để vật lý mượt khi slow-mo (ý từ GameManager cũ).
    /// Ưu tiên (<see cref="TimeScaleRules"/>): Tạm dừng &gt; hit-stop &gt; slow-mo ngắm. Hit-stop đo bằng thời gian thật
    /// nên không đụng đồng hồ Speed Rush (dùng unscaledDeltaTime) hay timer thời gian thật khác.
    /// </summary>
    public static class TimeScaleService
    {
        private static float baseFixedDeltaTime = 0.02f;
        private static float slowMo = 1f;
        private static bool paused;
        private static HitStopTimer hitStop;
        private static HitStopDriver driver;
        private static bool hitStopApplied;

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
            hitStop.Clear();
            hitStopApplied = false;
            driver = null;
        }

        public static void SetSlowMo(float scale)
        {
            slowMo = Mathf.Clamp(scale, 0.01f, 1f);
            Apply();
        }

        public static void ClearSlowMo() => SetSlowMo(1f);

        public static bool HitStopActive => hitStop.IsActive(Time.unscaledTimeAsDouble);

        /// <summary>Đứng hình <paramref name="seconds"/> giây thời gian thật (timeScale = <c>FeelConfig.hitStopTimeScale</c>); không có tác dụng khi đang Tạm dừng (Tạm dừng thắng).</summary>
        public static void HitStop(float seconds)
        {
            if (seconds <= 0f) return;
            EnsureDriver();
            hitStop.Begin(Time.unscaledTimeAsDouble, seconds);
            Apply();
        }

        /// <summary>Huỷ hit-stop đang chạy (đổi scene, test).</summary>
        public static void ClearHitStop()
        {
            hitStop.Clear();
            Apply();
        }

        /// <summary>Driver gọi mỗi frame: hết hạn hit-stop thì trả timeScale.</summary>
        internal static void Tick()
        {
            // Chỉ khi hit-stop vừa hết hạn (không ghi đè timeScale mà test/công cụ khác tự đặt).
            if (hitStopApplied && !HitStopActive) Apply();
        }

        public static void SetPaused(bool value)
        {
            var changed = paused != value;
            paused = value;
            Apply();
            if (changed) PausedChanged?.Invoke(value);
        }

        private static void Apply()
        {
            hitStopApplied = HitStopActive;
            Time.timeScale = ResolvedScale();
            Time.fixedDeltaTime = baseFixedDeltaTime * slowMo;
        }

        private static float ResolvedScale() =>
            TimeScaleRules.Resolve(paused, HitStopActive, FeelConfig.Current.hitStopTimeScale, slowMo);

        private static void EnsureDriver()
        {
            if (driver != null || !Application.isPlaying) return;
            var go = new GameObject("[HitStopDriver]") { hideFlags = HideFlags.HideAndDontSave };
            UnityEngine.Object.DontDestroyOnLoad(go);
            driver = go.AddComponent<HitStopDriver>();
        }

        /// <summary>Ẩn, sống qua đổi scene: đảm bảo hit-stop luôn hết hạn dù scene gọi nó đã bị huỷ.</summary>
        private sealed class HitStopDriver : MonoBehaviour
        {
            private void Update() => Tick();
        }
    }
}
