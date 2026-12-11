using System.Collections.Generic;
using Poinpy.Core;
using Poinpy.Gameplay;
using Poinpy.Run;
using UnityEngine;

namespace Poinpy.Coop
{
    /// <summary>
    /// Biến scene Game Solo thành CoopGame (5d): chạy ở <c>Awake</c> TRƯỚC mọi hệ thống khác (order −500, sau <c>GameContext</c>) rồi nạp roster 2 người vào
    /// <c>RunDirector/GameFlowController/SpeedRushClock/FallDeathLine/StageSession</c> – Runtime không biết gì về Co-op (PHASE5_PLAN §3.2).
    /// Việc làm: màn ngang, tắt slow-mo (Q3), sinh P2 (skin Q10, tint P1 cam/P2 xanh, đi xuyên nhau), dây + renderer, camera nhóm (zoom theo
    /// <see cref="CoopCameraMath"/>), vạch rơi nhóm (người đang được dây giữ được miễn), chia chạm theo nửa màn hình, lớp màu vùng.
    /// Debug PC/Editor: B = bật/tắt bot P2 (phím S/↓ dậm P1/P2 như sandbox). Chưa làm (5e): luật gục/đội thua, HUD 2 người, popup ngang, buff/điểm đội.
    /// </summary>
    [DefaultExecutionOrder(-500)]
    public sealed class CoopGameBootstrap : MonoBehaviour
    {
        /// <summary>P2 xuất hiện/hồi cạnh P1 lệch sang phải bấy nhiêu unit (hai người đi xuyên nhau nên không kẹt).</summary>
        public const float PartnerOffsetX = 1f;

        [SerializeField] private GameObject playerPrefab;
        [SerializeField] private PlayerLife player1;
        [SerializeField] private RunDirector director;
        [SerializeField] private GameFlowController flow;
        [SerializeField] private SpeedRushClock clock;
        [SerializeField] private FallDeathLine fallLine;
        [SerializeField] private StageSession session;
        [SerializeField] private GameCameraRig cameraRig;
        [SerializeField] private Camera viewCamera;

        private readonly List<GameObject> spawned = new List<GameObject>();
        private PlayerRoster roster;
        private RopeLink rope;
        private CoopCameraRig framing;
        private PointerZoneRouter router;
        private IPointerSource innerSource = new LegacyPointerSource();
        private Vector2Int routerScreen;
        private readonly CoopBot bot = new CoopBot();
        private bool botPlayer2;
        private bool placePartner;
        private CoopTeamScoring scoring;
        private readonly RescueTracker rescueTracker = new RescueTracker();

        public CoopTeamScoring Scoring => scoring;

        public PlayerRoster Roster => roster;
        public RopeLink Rope => rope;
        public CoopCameraRig Framing => framing;
        public PointerZoneRouter Router => router;
        public bool BotPlayer2 { get => botPlayer2; set { botPlayer2 = value; SetupInput(); } }

        private void Awake()
        {
            var balance = GameContext.Balance;
            if (balance == null || playerPrefab == null || player1 == null) { Debug.LogError("[CoopGameBootstrap] Thiếu GameBalance/playerPrefab/player1.", this); return; }

            Screen.orientation = ScreenOrientation.LandscapeLeft;
            TimeScaleService.SlowMoAllowed = false; // Q3

            var launcher1 = player1.GetComponent<PlayerLauncher>();
            launcher1.PlayerIndex = 0;
            var p2go = Instantiate(playerPrefab, player1.transform.position + Vector3.right * PartnerOffsetX, Quaternion.identity);
            p2go.name = "Player2";
            spawned.Add(p2go);
            var launcher2 = p2go.GetComponent<PlayerLauncher>();
            launcher2.PlayerIndex = 1;
            var life2 = p2go.GetComponent<PlayerLife>();

            ApplySkinAndTint(player1.gameObject, null, CoopZoneOverlay.P1Color);
            ApplySkinAndTint(p2go, CoopLaunchIntent.P2SkinId, CoopZoneOverlay.P2Color);
            IgnoreCollisionsBetween(player1.gameObject, p2go);

            roster = new PlayerRoster(new[] { new PlayerHandle(0, player1, launcher1), new PlayerHandle(1, life2, launcher2) });
            director.Roster = roster;
            flow.Roster = roster;
            clock.Roster = roster;
            fallLine.Roster = roster;
            session.Roster = roster;

            rope = RopeLink.Create(roster.Players[0], roster.Players[1], balance);
            RopeRenderer.Attach(rope);
            spawned.Add(rope.gameObject);

            // 5e-2b – luật đội (Runtime không biết Coop; mọi thứ cắm qua seam).
            scoring = new CoopTeamScoring(balance.teamRescueBonusPerSave, balance.teamMultiplierCap);
            session.ConfigurePlayers(roster.Count, scoring);                            // điểm + combo riêng từng người, điểm đội (#3)
            flow.Rewards = new CoopRunRewards(() => director.Run != null ? director.Run.Seed : 0); // Q9: coin theo điểm đội, 1 lần/run, vào save máy, buff skin P1
            flow.RecordsLeaderboard = false;                                             // Q14: Co-op không ghi Xếp hạng
            director.BuffMode = BuffMode.Coop;                                           // Q8: pool Co-op (có RopeRange), buff áp cả đội
            director.BossAim = new CoopBossAim(roster);                                  // Q12: boss nhắm luân phiên
            GameEvents.BuffsChanged += OnBuffsChanged;
            flow.DeathPolicy = new CoopTeamDeathPolicy(this, flow, balance);
            fallLine.MarginOverride = balance.coopFallLineMargin;
            fallLine.Exempt = handle => rope.IsHeld(handle.Index);
            framing = new CoopCameraRig(roster, balance, rope);
            cameraRig.FramingProvider = framing;

            life2.Respawned += OnPartnerMoved;
            GameEvents.StageStarted += OnStageStarted;
            SetupInput();
            spawned.Add(CoopZoneOverlay.Create(viewCamera, balance.levelWidth, this).gameObject);
        }

        private void OnDestroy()
        {
            GameEvents.StageStarted -= OnStageStarted;
            GameEvents.BuffsChanged -= OnBuffsChanged;
            if (roster != null && roster.Count > 1 && roster.Players[1].Life != null) roster.Players[1].Life.Respawned -= OnPartnerMoved;
            TimeScaleService.SlowMoAllowed = true;
            TimeScaleService.ClearSlowMo();
            Screen.orientation = ScreenOrientation.Portrait; // ra khỏi CoopGame (Hub/Solo dọc)
            foreach (var go in spawned) if (go != null) Destroy(go);
            spawned.Clear();
        }

        private static void ApplySkinAndTint(GameObject player, string skinId, Color tint)
        {
            var catalog = GameContext.SkinCatalog;
            if (!string.IsNullOrEmpty(skinId)) PlayerSkinApplier.Apply(player, catalog, skinId);
            var sr = player.GetComponentInChildren<SpriteRenderer>();
            if (sr != null) sr.color = tint; // Q10: tint P1 cam / P2 xanh
        }

        private static void IgnoreCollisionsBetween(GameObject a, GameObject b)
        {
            foreach (var ca in a.GetComponentsInChildren<Collider2D>())
            foreach (var cb in b.GetComponentsInChildren<Collider2D>())
                Physics2D.IgnoreCollision(ca, cb, true);
        }

        // ---------- P2 cạnh P1 khi sang ải / hồi sinh ----------

        private void OnStageStarted(int index, int total, StageType type, int biome)
        {
            placePartner = true;
            rescueTracker.ClearArmed();
        }

        /// <summary>Buff RopeRange cộng dồn (đã chặn ở trần trong <c>RunBuffs</c>) → độ dài dây hiệu dụng.</summary>
        private void OnBuffsChanged(IReadOnlyList<BuffChip> chips)
        {
            if (rope != null && director.Run != null) rope.RangeBonus = director.Run.Buffs.RopeRangeBonus;
        }

        /// <summary>Cứu bạn (Q7): treo dưới vạch rơi (đáy camera) hoặc hết lượt đang rơi, rồi được giữ và đáp an toàn → +1 cho đội.</summary>
        private void TrackRescues()
        {
            if (rope == null || viewCamera == null) return;
            var bottom = viewCamera.transform.position.y - viewCamera.orthographicSize;
            for (var i = 0; i < roster.Count && i < RescueTracker.PlayerCount; i++)
            {
                var p = roster.Players[i];
                var body = p.Life.GetComponent<Rigidbody2D>();
                var sample = new RescueSample
                {
                    Grounded = p.Life.GetComponent<PlayerGroundSensor>().IsGrounded,
                    Hanging = rope.IsHanging(i),
                    BelowFallLine = p.Transform.position.y < bottom,
                    OutOfLaunches = !p.Launcher.Charges.HasCharge,
                    Falling = body.velocity.y < 0f,
                    Downed = p.Life.IsDead,
                };
                if (rescueTracker.Update(i, sample)) scoring.AddRescue();
            }
        }

        private void OnPartnerMoved() => placePartner = true;

        private void PlacePartner()
        {
            placePartner = false;
            var p1 = roster.Players[0];
            var p2 = roster.Players[1];
            if (p2.Life.IsDead) return;
            var pos = p1.Transform.position + Vector3.right * PartnerOffsetX;
            p2.Transform.position = pos;
            var body = p2.Life.GetComponent<Rigidbody2D>();
            if (body != null) { body.position = pos; body.velocity = Vector2.zero; }
        }

        // ---------- Input: nửa trái P1, nửa phải P2 ----------

        private void SetupInput()
        {
            routerScreen = new Vector2Int(Screen.width, Screen.height);
            router = new PointerZoneRouter(innerSource, CoopLayout.Zones(routerScreen.x, routerScreen.y, botPlayer2));
            AssignPointerSources();
        }

        /// <summary>Thay nguồn con trỏ vật lý (test PlayMode đưa nguồn giả lập qua đúng router chia vùng như thật).</summary>
        public void UseInputSource(IPointerSource inner)
        {
            innerSource = inner;
            SetupInput();
        }

        private void AssignPointerSources()
        {
            if (roster == null) return;
            roster.Players[0].Launcher.PointerSource = router.Source(0);
            roster.Players[1].Launcher.PointerSource = botPlayer2 ? (IPointerSource)new NullPointerSource() : router.Source(1);
        }

        private sealed class NullPointerSource : IPointerSource
        {
            public bool DivePressed => false;
            public int GetSamples(List<PointerSample> buffer) => 0;
        }

        private void Update()
        {
            if (roster == null) return;
            if (Screen.width != routerScreen.x || Screen.height != routerScreen.y) SetupInput(); // xoay/đổi cỡ màn
            if (!Application.isEditor && !Debug.isDebugBuild) return;
            if (Input.GetKeyDown(KeyCode.B)) { BotPlayer2 = !botPlayer2; bot.Reset(); }
            if (Input.GetKeyDown(KeyCode.S)) roster.Players[0].Life.GetComponent<PlayerDive>().TryDive();
            if (Input.GetKeyDown(KeyCode.DownArrow)) roster.Players[1].Life.GetComponent<PlayerDive>().TryDive();
        }

        private void FixedUpdate()
        {
            if (roster == null) return;
            if (placePartner) PlacePartner();
            TrackRescues();
            if (botPlayer2) bot.Step(roster.Players[1], roster.Players[0]);
        }
    }
}
