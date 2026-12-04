using System;
using Poinpy.Core;

namespace Poinpy.Run
{
    /// <summary>Luật bảng hồi sinh (§7, #10, #23). Thuần C# để test.</summary>
    public static class ReviveRules
    {
        /// <summary>Còn được hồi sinh bằng quảng cáo không (tối đa <paramref name="maxPerRun"/> lần cho cả run, không reset theo ải).</summary>
        public static bool CanOfferAdRevive(int usedThisRun, int maxPerRun) => usedThisRun < maxPerRun;

        /// <summary>Giây còn lại của đếm ngược (không âm).</summary>
        public static float Remaining(float totalSeconds, float elapsedSeconds) =>
            Math.Max(0f, totalSeconds - Math.Max(0f, elapsedSeconds));

        public static bool IsExpired(float totalSeconds, float elapsedSeconds) =>
            Remaining(totalSeconds, elapsedSeconds) <= 0f;

        /// <summary>Độ mờ nền đen, kẹp trong khoảng GDD cho phép.</summary>
        public static float OverlayAlpha(float alpha, float min, float max)
        {
            if (max < min) (min, max) = (max, min);
            return Math.Min(Math.Max(alpha, min), max);
        }

        public static string MessageKey(DeathCause cause)
        {
            switch (cause)
            {
                case DeathCause.Fall: return "revive.fall";
                case DeathCause.Enemy: return "revive.enemy";
                case DeathCause.Hazard: return "revive.hazard";
                case DeathCause.BossProjectile: return "revive.boss";
                case DeathCause.TimeUp: return "revive.timeup";
                default: return "revive.fall";
            }
        }
    }
}
