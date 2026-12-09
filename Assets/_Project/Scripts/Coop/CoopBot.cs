using Poinpy.Gameplay;
using UnityEngine;

namespace Poinpy.Coop
{
    /// <summary>
    /// Bot P2 (debug/test): đứng yên đủ lâu trên đất thì phóng về phía P1. Điều kiện theo thời gian vật lý, không theo frame (PHASE5_PLAN §4.5).
    /// Gọi <see cref="Step"/> từ <c>FixedUpdate</c>. Dùng chung cho sandbox và scene CoopGame.
    /// </summary>
    public sealed class CoopBot
    {
        public const float SettleSeconds = 0.6f;

        private float stableSince = float.PositiveInfinity;

        public void Reset() => stableSince = float.PositiveInfinity;

        public void Step(PlayerHandle bot, PlayerHandle target)
        {
            var grounded = bot.Life.GetComponent<PlayerGroundSensor>().IsGrounded;
            if (!grounded || bot.Life.IsDead) { stableSince = float.PositiveInfinity; return; }
            if (float.IsPositiveInfinity(stableSince)) stableSince = Time.time;
            if (Time.time - stableSince < SettleSeconds || !bot.Launcher.CanLaunch) return;

            var dx = Mathf.Sign(target.Transform.position.x - bot.Transform.position.x);
            bot.Launcher.TryLaunch(new Vector2(0.6f * dx, 2.5f));
            stableSince = float.PositiveInfinity;
        }
    }
}
