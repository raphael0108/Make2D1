using Poinpy.Core;
using Poinpy.Run;
using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Rơi vực (#41): player thấp hơn mép dưới khung camera + <c>cameraFallMargin</c> = chết (<see cref="DeathCause.Fall"/>).
    /// Camera chỉ đi lên (<see cref="GameCameraRig"/>) nên đây là "vạch chết" bám theo độ cao cao nhất; rơi xuống tầng dưới còn trong khung thì sống.
    /// </summary>
    public class FallDeathLine : MonoBehaviour
    {
        [SerializeField] private PlayerLife life;
        [SerializeField] private RunDirector director;
        [SerializeField] private Camera viewCamera;

        private const int GraceFrames = 3;

        private int ignoreUntilFrame;
        private PlayerRoster roster;

        /// <summary>Người chơi bị xét rơi vực; mặc định roster Solo quanh <c>life</c>. Co-op gán roster 2 người (và thay luật bằng death policy ở 5e).</summary>
        public PlayerRoster Roster
        {
            get => roster ??= PlayerRoster.Solo(life);
            set => roster = value;
        }

        /// <summary>Co-op: người được miễn (vd. đang được dây giữ) không bị xét rơi vực. Null = không miễn ai (Solo).</summary>
        public System.Func<PlayerHandle, bool> Exempt { get; set; }

        /// <summary>Co-op: lề vạch rơi nhóm (<c>coopFallLineMargin</c>); null = <c>cameraFallMargin</c> như Solo.</summary>
        public float? MarginOverride { get; set; }

        private void Awake() => roster ??= PlayerRoster.Solo(life);

        private void OnEnable()
        {
            foreach (var p in Roster.Players) p.Life.Respawned += OnTeleported;
            GameEvents.StageStarted += OnStageStarted;
        }

        private void OnDisable()
        {
            foreach (var p in Roster.Players) p.Life.Respawned -= OnTeleported;
            GameEvents.StageStarted -= OnStageStarted;
        }

        private void OnStageStarted(int index, int total, StageType type, int biome) => OnTeleported();

        /// <summary>Vừa dịch chuyển player (hồi sinh/sang ải): camera cần vài frame để nhảy theo, chưa xét rơi.</summary>
        private void OnTeleported() => ignoreUntilFrame = Time.frameCount + GraceFrames;

        private void LateUpdate()
        {
            if (Time.frameCount < ignoreUntilFrame || viewCamera == null || (director != null && director.Transitioning)) return;
            var balance = GameContext.Balance;
            var margin = MarginOverride ?? (balance != null ? balance.cameraFallMargin : 1.5f);
            var bottom = viewCamera.transform.position.y - viewCamera.orthographicSize;
            var players = Roster.Players;
            for (var i = 0; i < players.Count; i++)
            {
                var life = players[i].Life;
                if (life.IsDead || (Exempt != null && Exempt(players[i]))) continue;
                if (FallRules.IsFallen(life.transform.position.y, bottom, margin)) life.Die(DeathCause.Fall);
            }
        }
    }
}
