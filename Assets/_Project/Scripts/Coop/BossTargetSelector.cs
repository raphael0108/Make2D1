namespace Poinpy.Coop
{
    /// <summary>
    /// Chọn mục tiêu boss khi có hai người (PHASE5_PLAN Q12, GDD §10 #75): luân phiên P1/P2 mỗi skill (bỏ qua người đang gục),
    /// và người "cao nhất" cho <c>KeepAbovePlayer</c>. Thuần logic.
    /// </summary>
    public class BossTargetSelector
    {
        public const int PlayerCount = 2;

        private int last = PlayerCount - 1; // lần chọn đầu tiên ra P1 (index 0)

        public int LastTarget => last;

        /// <param name="aliveMask">Bit i = người i còn chơi (không gục).</param>
        /// <returns>Index người bị nhắm; -1 nếu không còn ai.</returns>
        public int NextTarget(int aliveMask)
        {
            for (var step = 1; step <= PlayerCount; step++)
            {
                var candidate = (last + step) % PlayerCount;
                if ((aliveMask & (1 << candidate)) == 0) continue;
                last = candidate;
                return candidate;
            }
            return -1;
        }

        /// <summary>Người cao nhất trong số còn chơi; hòa → P1. -1 nếu không còn ai.</summary>
        public static int HighestPlayer(float y0, float y1, int aliveMask)
        {
            var a = (aliveMask & 1) != 0;
            var b = (aliveMask & 2) != 0;
            if (a && b) return y1 > y0 ? 1 : 0;
            return a ? 0 : b ? 1 : -1;
        }

        public void Reset() => last = PlayerCount - 1;
    }
}
