using System.Collections;
using Poinpy.Core;
using Poinpy.Gameplay;
using Poinpy.Run;
using UnityEngine;

namespace Poinpy.Coop
{
    /// <summary>
    /// Luật chết của đội cắm vào <c>GameFlowController.DeathPolicy</c> (Q4): một người chết (bẫy/quái/boss/rơi vực không được dây giữ) = *gục*,
    /// đội vẫn chơi, người đó hồi cạnh bạn sau <c>coopDownedSeconds</c> + bất tử; chỉ khi người kia cũng đang gục thì mới mở mạng dự phòng/bảng Hồi sinh.
    /// (Trước đây co-op dùng luật Solo: P2 rơi = cả đội dừng ở bảng Hồi sinh → P1 hết điều khiển được – lỗi 0a.)
    /// </summary>
    public sealed class CoopTeamDeathPolicy : IDeathPolicy
    {
        private readonly MonoBehaviour host;
        private readonly GameFlowController flow;
        private readonly GameBalance balance;

        public CoopTeamDeathPolicy(MonoBehaviour host, GameFlowController flow, GameBalance balance)
        {
            this.host = host;
            this.flow = flow;
            this.balance = balance;
        }

        public DeathDecision Decide(PlayerRoster roster, PlayerHandle died, DeathCause cause)
        {
            foreach (var other in roster.Players)
                if (other.Index != died.Index && other.Life.IsDead) return DeathDecision.TeamDown;
            host.StartCoroutine(Recover(roster, died));
            return DeathDecision.Ignore;
        }

        private IEnumerator Recover(PlayerRoster roster, PlayerHandle who)
        {
            var wait = balance.coopDownedSeconds;
            while (wait > 0f) { wait -= Time.deltaTime; yield return null; } // thời gian game: tạm dừng thì dừng đếm
            if (flow.State != GameFlowState.Playing || !who.Life.IsDead) yield break; // đội đã thua / đã hồi bằng đường khác
            foreach (var other in roster.Players)
            {
                if (other.Index == who.Index) continue;
                var pos = other.Transform.position + Vector3.right * CoopGameBootstrap.PartnerOffsetX * (who.Index == 0 ? -1f : 1f);
                who.Life.RespawnAt(pos, balance.coopRespawnInvulnerableSeconds);
            }
        }
    }
}
