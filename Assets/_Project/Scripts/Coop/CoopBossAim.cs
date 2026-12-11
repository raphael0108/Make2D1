using Poinpy.Gameplay;
using UnityEngine;

namespace Poinpy.Coop
{
    /// <summary>Boss nhắm luân phiên P1/P2 mỗi skill (Q12, <see cref="BossTargetSelector"/>); vùng cảnh báo tô màu người bị nhắm (cam P1 / xanh P2).</summary>
    public sealed class CoopBossAim : IBossAim
    {
        private readonly PlayerRoster roster;
        private readonly BossTargetSelector selector = new BossTargetSelector();

        public CoopBossAim(PlayerRoster roster) => this.roster = roster;

        public bool AnyAlive => AliveMask() != 0;

        public PlayerLife PickTarget()
        {
            var index = selector.NextTarget(AliveMask());
            return index < 0 ? null : roster.Players[index].Life;
        }

        public Color? TintFor(PlayerLife target)
        {
            for (var i = 0; i < roster.Count; i++)
                if (roster.Players[i].Life == target) return i == 0 ? CoopZoneOverlay.P1Color : CoopZoneOverlay.P2Color;
            return null;
        }

        private int AliveMask()
        {
            var mask = 0;
            for (var i = 0; i < roster.Count && i < BossTargetSelector.PlayerCount; i++)
                if (!roster.Players[i].Life.IsDead) mask |= 1 << i;
            return mask;
        }
    }
}
