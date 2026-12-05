using System;
using System.Collections;
using System.Collections.Generic;
using Cinemachine;
using Poinpy.Core;
using Poinpy.Gameplay;
using Poinpy.Meta;
using Poinpy.UI;
using UnityEngine;

namespace Poinpy.Run
{
    /// <summary>
    /// Điều khiển scene Tutorial (PHASE4_PLAN §3.3): dựng Intro Stage từ chunk cố định, nối tín hiệu gameplay vào
    /// <see cref="TutorialFlow"/>, áp <see cref="InputGate"/> theo bước, đặt lại player tại điểm của bước khi chết (không bao giờ thua),
    /// và kết thúc → lưu <c>ftueCompleted</c> (mode Ftue) → Hub. Scene này KHÔNG có <c>GameFlowController</c>/<c>RunSettlement</c>
    /// nên không thể cộng coin/thưởng. Mọi thứ gọi từ ngoài dùng được ngay sau Awake; dựng ải chạy ở Start như <see cref="RunDirector"/>.
    /// </summary>
    public class TutorialDirector : MonoBehaviour
    {
        /// <summary>Test: ép tỉ lệ khung (batch có thể là cửa sổ ngang). null = theo màn hình.</summary>
        public static float? AspectOverride;

        [SerializeField] private StageBuilder builder;
        [SerializeField] private BiomeCatalog catalog;
        [SerializeField] private PlayerLife life;
        [SerializeField] private PlayerLauncher launcher;
        [SerializeField] private RespawnService respawn;
        [SerializeField] private StageSession session;
        [SerializeField] private GameCameraRig cameraRig;
        [SerializeField] private CinemachineConfiner2D confiner;
        [SerializeField] private PolygonCollider2D cameraBounds;
        [SerializeField] private Transform killZone;
        [SerializeField] private ScreenFader fader;
        [SerializeField] private BuffChoicePanel buffPanel;
        [SerializeField] private HudView hud;
        [SerializeField] private TutorialHud tutorialHud;
        [Tooltip("3 buff cố định của bước Chọn buff.")]
        [SerializeField] private RoguelikeBuff[] buffs;

        private GameBalance balance;
        private IReadOnlyList<TutorialStepSpec> steps;
        private PlayerDive dive;
        private PlayerWallBounce wall;
        private Collider2D body;
        private RunBuffs runBuffs;
        private RunBuffApplier buffApplier;
        private BuffRules buffRules;
        private float aimHeldSeconds;
        private bool respawning;
        private bool finishing;
        private int lessonFirst;
        private int lessonLast;

        public TutorialMode Mode { get; private set; }
        public TutorialFlow Flow { get; private set; }
        public StageLayout Layout { get; private set; }
        public StageBuildResult Stage { get; private set; }
        public IReadOnlyList<TutorialStepSpec> Steps => steps;
        public PlayerLife Life => life;
        public PlayerLauncher Launcher => launcher;
        public StageSession Session => session;
        /// <summary>Ải đã dựng và flow đã chạy.</summary>
        public bool Ready { get; private set; }
        public bool Respawning => respawning;
        /// <summary>Số lần đặt lại player (chết/rơi).</summary>
        public int RespawnCount { get; private set; }
        /// <summary>Thoát scene xong (đã ghi save nếu cần, đã gọi load Hub).</summary>
        public bool Finished { get; private set; }

        private void Awake()
        {
            balance = GameContext.Balance;
            TutorialLauncher.TryConsume(out var request);
            Mode = request.Mode;
            steps = TutorialSteps.CreateDefault(balance);
            ResolveRange(request);

            Flow = new TutorialFlow(steps);
            buffRules = balance != null ? BuffRules.FromBalance(balance) : default;
            runBuffs = new RunBuffs(buffRules);
            if (balance != null && launcher != null) buffApplier = new RunBuffApplier(launcher, balance, SkinLoadout.None(null));

            dive = life.GetComponent<PlayerDive>();
            wall = life.GetComponent<PlayerWallBounce>();
            body = life.GetComponent<Collider2D>();
            ApplyEquippedSkin();

            if (hud != null) hud.SetPauseVisible(false);
        }

        private void ResolveRange(TutorialRequest request)
        {
            lessonFirst = 0;
            lessonLast = steps.Count - 1;
            if (request.Mode != TutorialMode.Lesson) return;
            var lessons = TutorialSteps.Lessons;
            var index = Mathf.Clamp(request.Lesson, 0, lessons.Length - 1);
            lessonFirst = lessons[index].FirstStep;
            lessonLast = lessons[index].LastStep;
        }

        /// <summary>Chỉ ngoại hình skin đang mặc; KHÔNG áp buff skin/khiên (lượt luôn 2 như lời dạy – Q6).</summary>
        private void ApplyEquippedSkin()
        {
            if (launcher == null) return;
            var id = SaveSystem.Instance != null ? SaveSystem.Instance.Data.equippedSkin : null;
            if (string.IsNullOrEmpty(id) && balance != null) id = balance.defaultSkinId;
            PlayerSkinApplier.Apply(launcher.gameObject, GameContext.SkinCatalog, id);
        }

        private void OnEnable()
        {
            Flow.StepStarted += OnStepStarted;
            Flow.StepReset += OnStepReset;
            Flow.Finished += OnFlowFinished;

            GameEvents.PlayerLaunched += OnLaunched;
            GameEvents.PlayerLanded += OnLanded;
            GameEvents.FruitCollected += OnFruit;
            GameEvents.CoinCollected += OnCoin;
            GameEvents.EnemyKilled += OnEnemyKilled;
            GameEvents.PortalReached += OnPortal;
            TutorialZone.Entered += OnZoneEntered;
            if (dive != null) dive.DiveStarted += OnDive;
            if (wall != null) wall.Bounced += OnWallBounced;
            life.Died += OnDied;
            if (tutorialHud != null)
            {
                tutorialHud.ConfirmClicked += Confirm;
                tutorialHud.SkipClicked += Skip;
            }
        }

        private void OnDisable()
        {
            Flow.StepStarted -= OnStepStarted;
            Flow.StepReset -= OnStepReset;
            Flow.Finished -= OnFlowFinished;

            GameEvents.PlayerLaunched -= OnLaunched;
            GameEvents.PlayerLanded -= OnLanded;
            GameEvents.FruitCollected -= OnFruit;
            GameEvents.CoinCollected -= OnCoin;
            GameEvents.EnemyKilled -= OnEnemyKilled;
            GameEvents.PortalReached -= OnPortal;
            TutorialZone.Entered -= OnZoneEntered;
            if (dive != null) dive.DiveStarted -= OnDive;
            if (wall != null) wall.Bounced -= OnWallBounced;
            life.Died -= OnDied;
            if (tutorialHud != null)
            {
                tutorialHud.ConfirmClicked -= Confirm;
                tutorialHud.SkipClicked -= Skip;
            }
            TimeScaleService.SetPaused(false);
            TimeScaleService.ClearSlowMo();
        }

        private void Start() => StartCoroutine(BeginRoutine());

        // ---------- Dựng ải ----------

        private IEnumerator BeginRoutine()
        {
            launcher.InputEnabled = false;
            if (AspectOverride.HasValue && cameraRig != null) cameraRig.SetAspectOverride(AspectOverride);
            if (fader != null) fader.SetBlack(true);

            if (!BuildStage())
            {
                Debug.LogError("[TutorialDirector] Không dựng được Intro Stage – giữ màn đen.", this);
                yield break;
            }
            FillDemoDrags();

            var first = steps[lessonFirst];
            var spawn = RespawnPointFor(first);
            life.ResetForStage(spawn);
            launcher.ResetForStage();
            respawn.ResetForStage(spawn);
            session.BeginStage();
            if (cameraRig != null) cameraRig.Warp();
            GameEvents.RaiseStageStarted(0, 1, StageType.SpeedRush, 0);
            GameEvents.RaiseStageHeightsConfigured(Framing.TargetHeight, Array.Empty<float>());

            Flow.Begin(lessonFirst, lessonLast);
            if (fader != null) yield return fader.FadeIn(balance != null ? balance.stageFadeSeconds : 0.35f);
            Ready = true;
            launcher.InputEnabled = true;
        }

        private StageFraming Framing;

        private bool BuildStage()
        {
            var biome = catalog != null ? catalog.Get(0) : null;
            if (builder == null || biome == null || balance == null) return false;

            var rules = TutorialStageLayout.Rules(balance);
            Layout = TutorialStageLayout.Build(TutorialChunkLibrary.Create(), rules);
            if (Layout.Errors.Count > 0)
            {
                Debug.LogError($"[TutorialDirector] Intro Stage lỗi: {string.Join("; ", Layout.Errors)}", this);
                return false;
            }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            foreach (var error in StageLayoutValidator.Validate(Layout, TutorialStageLayout.ValidationRules(balance, Layout)))
                Debug.LogError($"[TutorialDirector] Intro Stage: {error}", this);
#endif
            Stage = builder.Build(Layout, biome);
            Framing = StageFraming.For(Stage);
            ApplyFraming();
            return true;
        }

        private void ApplyFraming()
        {
            if (cameraBounds != null)
            {
                const float w = StageFraming.HalfWidth;
                cameraBounds.points = new[]
                {
                    new Vector2(-w, Framing.CameraBottom), new Vector2(w, Framing.CameraBottom),
                    new Vector2(w, Framing.CameraTop), new Vector2(-w, Framing.CameraTop),
                };
            }
            if (confiner != null) confiner.InvalidateCache();
            if (killZone != null)
            {
                var p = killZone.position;
                var margin = balance != null ? balance.cameraFallMargin : 0f;
                killZone.position = new Vector3(p.x, Framing.KillZoneY - margin, p.z);
            }
        }

        /// <summary>Hướng kéo mẫu (units) cho các bước có gợi ý Drag, tính từ điểm đặt lại của bước tới bục đích (cũng là dữ liệu cho TUT_Drag ở 4c).</summary>
        private void FillDemoDrags()
        {
            var world = TutorialLaunchPlanner.FromLayout(Layout, PlannerPhysics.From(balance, Physics2D.gravity.y));
            foreach (var step in steps)
            {
                if (step.hintKind != TutorialHintKind.Drag) continue;
                var goal = GoalZone(step);
                if (goal < 0) continue;
                var from = RespawnPointFor(step) - Stage.PlayerStart;
                var target = TutorialZone.Find(goal);
                if (target == null) continue;
                var r = target.WorldRect;
                var surface = SurfaceIndexAt(world, r.xMin, target.transform.position.y - Stage.PlayerStart.y);
                if (surface < 0) continue;
                step.demoDrag = TutorialLaunchPlanner.DemoDrag(world, new Vector2(from.x, from.y), surface,
                    Mathf.Max(r.xMin, world.Surfaces[surface].X0) + 0.3f, Mathf.Min(r.xMax, world.Surfaces[surface].X1) - 0.3f);
            }
        }

        private static int SurfaceIndexAt(PlannerWorld world, float x, float s)
        {
            for (var i = 0; i < world.Surfaces.Count; i++)
            {
                var surface = world.Surfaces[i];
                if (Mathf.Abs(surface.S - s) < 0.05f && x >= surface.X0 - 0.01f && x <= surface.X1) return i;
            }
            return -1;
        }

        /// <summary>Zone đích của bước (yêu cầu Landed đầu tiên có zoneId), -1 nếu không có.</summary>
        private static int GoalZone(TutorialStepSpec step)
        {
            foreach (var r in step.requirements)
                if (r.kind == TutorialSignalKind.Landed && r.zoneId >= 0) return r.zoneId;
            return -1;
        }

        // ---------- Vòng lặp ----------

        private void Update()
        {
            if (!Ready || finishing) return;
            if (!respawning) Flow.Tick(Time.unscaledDeltaTime);
            TrackAimHold();
        }

        private void TrackAimHold()
        {
            var step = Flow.Current;
            if (step == null || step.id != TutorialStepId.Aim || respawning) return;
            var valid = launcher.IsAiming && balance != null && launcher.AimDirection.magnitude >= balance.minDragDistance;
            if (!valid)
            {
                aimHeldSeconds = 0f;
                return;
            }
            aimHeldSeconds += Time.unscaledDeltaTime;
            var needed = balance != null ? balance.tutorialAimHoldSeconds : 0.6f;
            if (aimHeldSeconds >= needed)
            {
                aimHeldSeconds = 0f;
                Flow.Notify(new TutorialSignal(TutorialSignalKind.AimHeld));
            }
        }

        // ---------- Bước ----------

        private void OnStepStarted(TutorialStepSpec step)
        {
            aimHeldSeconds = 0f;
            launcher.Gate = step.gate;
            if (tutorialHud != null)
            {
                var confirmKey = step.IsConfirmOnly ? ConfirmLabel(step) : null;
                tutorialHud.ShowStep(step.titleKey, step.bodyKey, confirmKey);
            }
            if (step.id == TutorialStepId.Buff) StartCoroutine(ChooseBuffRoutine());
        }

        private string ConfirmLabel(TutorialStepSpec step)
        {
            if (step.id == TutorialStepId.Welcome) return "tut.start";
            return Mode == TutorialMode.Ftue ? "tut.to_hub" : "tut.to_tutorial_hub";
        }

        /// <summary>Bấm nút xác nhận (Welcome/Complete).</summary>
        public void Confirm()
        {
            if (!Flow.IsRunning) return;
            Flow.Notify(new TutorialSignal(TutorialSignalKind.Confirm));
        }

        /// <summary>Bỏ qua toàn bộ (Phiên 4c thêm hộp xác nhận trước khi gọi).</summary>
        public void Skip()
        {
            if (finishing) return;
            if (Flow.IsRunning) Flow.Skip();
            else Exit();
        }

        private IEnumerator ChooseBuffRoutine()
        {
            yield return null; // sau khi StepStarted trả về hết
            if (buffPanel == null || buffs == null || buffs.Length == 0)
            {
                Flow.Notify(new TutorialSignal(TutorialSignalKind.BuffPicked));
                yield break;
            }
            var choices = new List<RoguelikeBuff>(buffs);
            RoguelikeBuff picked = null;
            TimeScaleService.SetPaused(true);
            buffPanel.Show(choices, buffRules, b => picked = b);
            while (picked == null) yield return null;
            buffPanel.Hide();
            TimeScaleService.SetPaused(false);

            if (runBuffs.Add(picked.effect)) buffApplier?.Apply(runBuffs); // áp tới hết tutorial, không lưu (Q9)
            Flow.Notify(new TutorialSignal(TutorialSignalKind.BuffPicked));
        }

        // ---------- Tín hiệu gameplay ----------

        private void OnLaunched(bool fromGround) =>
            Flow.Notify(new TutorialSignal(TutorialSignalKind.Launched, -1, fromGround ? 1 : 0));

        private Vector2 Feet => body != null ? new Vector2(body.bounds.center.x, body.bounds.min.y) : (Vector2)life.transform.position;

        private void OnLanded()
        {
            var feet = Feet;
            var raised = false;
            foreach (var zone in TutorialZone.All)
            {
                if (zone == null || !zone.ContainsFeet(feet)) continue;
                Flow.Notify(new TutorialSignal(TutorialSignalKind.Landed, zone.ZoneId));
                raised = true;
            }
            if (!raised) Flow.Notify(new TutorialSignal(TutorialSignalKind.Landed));
        }

        private void OnFruit(FruitType type, Vector3 position) =>
            Flow.Notify(new TutorialSignal(TutorialSignalKind.FruitCollected, -1, session.Combo.Count));

        private void OnCoin(Vector3 position) =>
            Flow.Notify(new TutorialSignal(TutorialSignalKind.CoinCollected, -1, session.Combo.Count));

        private void OnEnemyKilled(Vector3 position) => Flow.Notify(new TutorialSignal(TutorialSignalKind.EnemyKilled));

        private void OnPortal() => Flow.Notify(new TutorialSignal(TutorialSignalKind.PortalReached));

        private void OnZoneEntered(int zoneId) => Flow.Notify(new TutorialSignal(TutorialSignalKind.ZoneEntered, zoneId));

        private void OnDive() => Flow.Notify(new TutorialSignal(TutorialSignalKind.DiveStarted));

        private void OnWallBounced() => Flow.Notify(new TutorialSignal(TutorialSignalKind.WallBounced));

        private void OnDied(DeathCause cause)
        {
            if (!Flow.IsRunning)
            {
                StartCoroutine(RespawnRoutine(null)); // vẫn không được kẹt ở trạng thái chết
                return;
            }
            Flow.Notify(new TutorialSignal(TutorialSignalKind.Died));
        }

        // ---------- Đặt lại (không bao giờ thua) ----------

        private void OnStepReset(TutorialStepSpec step) => StartCoroutine(RespawnRoutine(step));

        /// <summary>Điểm đặt lại của bước: zone <see cref="TutorialStepSpec.respawnZoneId"/>, không có thì điểm xuất phát.</summary>
        public Vector3 RespawnPointFor(TutorialStepSpec step)
        {
            var zone = step != null && step.respawnZoneId >= 0 ? TutorialZone.Find(step.respawnZoneId) : null;
            return zone != null ? zone.RespawnPoint : Stage.PlayerStart;
        }

        private IEnumerator RespawnRoutine(TutorialStepSpec step)
        {
            if (respawning) yield break;
            respawning = true;
            launcher.InputEnabled = false;
            var fade = balance != null ? balance.tutorialRespawnFadeSeconds : 0.3f;
            if (fader != null) yield return fader.FadeOut(fade);

            var point = RespawnPointFor(step ?? Flow.Current);
            life.RespawnAt(point, balance != null ? balance.tutorialRespawnInvulnerableSeconds : 1f);
            respawn.ResetForStage(point);
            RespawnCount++;

            if (fader != null) yield return fader.FadeIn(fade);
            respawning = false;
            launcher.InputEnabled = true;
        }

        // ---------- Kết thúc ----------

        private void OnFlowFinished(bool skipped) => Exit();

        private void Exit()
        {
            if (finishing) return;
            finishing = true;
            launcher.InputEnabled = false;
            TimeScaleService.ClearSlowMo();
            if (Mode == TutorialMode.Ftue)
            {
                if (SaveSystem.Instance != null) SaveSystem.Instance.SetFtueCompleted(true); // JSON + PlayerPrefs, trước khi load Hub
            }
            else
            {
                HubLaunchIntent.RequestTutorialHub();
            }
            Finished = true;
            SceneLoader.Load(SceneId.Hub);
        }
    }
}
