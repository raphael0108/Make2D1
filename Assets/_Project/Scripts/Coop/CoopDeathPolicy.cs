using System;

namespace Poinpy.Coop
{
    public enum CoopDownCause
    {
        None,
        Hazard,
        Fall,
    }

    /// <summary>Quan sát một người ở mỗi tick (sau khi khiên đã chặn: <see cref="HazardHit"/> chỉ true khi khiên không cứu được).</summary>
    public struct CoopDeathSample
    {
        /// <summary>Dưới vạch rơi của nhóm.</summary>
        public bool BelowFallLine;
        /// <summary>Dây đang giữ (người kia neo trên đất, dây căng) → rơi vực không chết.</summary>
        public bool Held;
        /// <summary>Chạm bẫy/quái/boss gây chết.</summary>
        public bool HazardHit;
    }

    public struct CoopDeathTick
    {
        /// <summary>Bit i = người i vừa gục tick này.</summary>
        public int NewlyDownedMask;
        /// <summary>Bit i = người i vừa hồi cạnh bạn tick này (bắt đầu bất tử).</summary>
        public int RespawnedMask;
        public bool TeamLost;
    }

    /// <summary>
    /// Luật gục/hồi/thua đội (PHASE5_PLAN §3.3, Q4, GDD §10 #75). Một người chết do bẫy/quái/boss hoặc rơi vực mà dây không
    /// giữ → <b>gục</b> <c>downedSeconds</c> rồi hồi cạnh bạn + bất tử <c>invulnerableSeconds</c>. Đội thua khi cả hai
    /// cùng gục (hoặc một người gục nếu <c>loseOnlyWhenBothDown</c> = false); trạng thái thua giữ tới <see cref="ResetForRevive"/>.
    /// Khi bất tử chỉ miễn nhiễm bẫy/quái/boss, vẫn có thể gục vì rơi vực.
    /// </summary>
    public class CoopDeathPolicy
    {
        public const int PlayerCount = 2;

        private readonly float downedSeconds;
        private readonly float invulnerableSeconds;
        private readonly bool loseOnlyWhenBothDown;
        private readonly float[] downTimer = new float[PlayerCount];
        private readonly float[] invulnerable = new float[PlayerCount];
        private readonly CoopDownCause[] cause = new CoopDownCause[PlayerCount];
        private readonly bool[] down = new bool[PlayerCount];

        public bool TeamLost { get; private set; }

        public CoopDeathPolicy(float downedSeconds, float invulnerableSeconds, bool loseOnlyWhenBothDown = true)
        {
            this.downedSeconds = Math.Max(0f, downedSeconds);
            this.invulnerableSeconds = Math.Max(0f, invulnerableSeconds);
            this.loseOnlyWhenBothDown = loseOnlyWhenBothDown;
        }

        public bool IsDown(int index) => down[index];

        public CoopDownCause CauseOf(int index) => cause[index];

        public bool IsInvulnerable(int index) => invulnerable[index] > 0f;

        public float DownSecondsLeft(int index) => down[index] ? downTimer[index] : 0f;

        public CoopDeathTick Tick(float dt, in CoopDeathSample p0, in CoopDeathSample p1)
        {
            var result = new CoopDeathTick();
            if (TeamLost)
            {
                result.TeamLost = true;
                return result;
            }

            dt = Math.Max(0f, dt);
            Evaluate(0, p0, ref result);
            Evaluate(1, p1, ref result);

            if (TeamIsOut())
            {
                TeamLost = true;
                result.TeamLost = true;
                return result;
            }

            for (var i = 0; i < PlayerCount; i++)
            {
                if (invulnerable[i] > 0f) invulnerable[i] = Math.Max(0f, invulnerable[i] - dt);
                // Hồi sau khi hết thời gian gục (không tính trong tick vừa gục).
                if (!down[i] || (result.NewlyDownedMask & (1 << i)) != 0) continue;
                downTimer[i] -= dt;
                if (downTimer[i] > 0f) continue;
                down[i] = false;
                cause[i] = CoopDownCause.None;
                downTimer[i] = 0f;
                invulnerable[i] = invulnerableSeconds;
                result.RespawnedMask |= 1 << i;
            }
            return result;
        }

        /// <summary>Hồi sinh đội (bảng hồi sinh): cả hai sống lại, bất tử, bỏ trạng thái thua.</summary>
        public void ResetForRevive()
        {
            TeamLost = false;
            for (var i = 0; i < PlayerCount; i++)
            {
                down[i] = false;
                downTimer[i] = 0f;
                cause[i] = CoopDownCause.None;
                invulnerable[i] = invulnerableSeconds;
            }
        }

        private void Evaluate(int index, in CoopDeathSample sample, ref CoopDeathTick result)
        {
            if (down[index]) return;

            var fell = sample.BelowFallLine && !sample.Held;
            var hit = sample.HazardHit && invulnerable[index] <= 0f;
            if (!fell && !hit) return;

            down[index] = true;
            downTimer[index] = downedSeconds;
            cause[index] = hit ? CoopDownCause.Hazard : CoopDownCause.Fall;
            result.NewlyDownedMask |= 1 << index;
        }

        private bool TeamIsOut() => loseOnlyWhenBothDown ? down[0] && down[1] : down[0] || down[1];
    }
}
