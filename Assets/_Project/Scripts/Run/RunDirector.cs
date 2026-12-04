using System;
using System.Collections;
using Cinemachine;
using Poinpy.Core;
using Poinpy.Gameplay;
using Poinpy.UI;
using UnityEngine;

namespace Poinpy.Run
{
    /// <summary>
    /// Điều khiển một run trong scene Game (PHASE2_PLAN §2): nhận <see cref="RunRequest"/> từ <see cref="RunLauncher"/>
    /// (mở thẳng scene Game → Khu Vườn, seed ngẫu nhiên), dựng lần lượt <c>stagesPerRun</c> ải, chuyển ải qua Portal có fade.
    /// Mỗi ải: sinh layout theo seed con → kiểm tra → dựng → đặt lại player/lượt/checkpoint/combo → camera bounds + KillZone.
    /// Ải 4 tạm chạy như ải thường (boss ở Phiên 4), chưa có buff (Phiên 5a). Rơi vực theo camera: <see cref="FallDeathLine"/>.
    /// </summary>
    public class RunDirector : MonoBehaviour
    {
        private const int MaxGenerateAttempts = 5;
        private const float ProgressStep = 0.05f;

        [SerializeField] private StageBuilder builder;
        [SerializeField] private ChunkPool chunkPool;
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
        [Tooltip("≥ 0: dùng seed này cho mọi run (tái lập lỗi). < 0: seed từ Hub / ngẫu nhiên.")]
        [SerializeField] private int debugSeed = -1;

        private GameBalance balance;
        private float bestHeight;
        private float lastRaisedHeight;

        public RunState Run { get; private set; }
        public BiomeConfig Biome { get; private set; }
        public StageBuildResult Stage { get; private set; }
        public StageFraming Framing { get; private set; }
        /// <summary>Đang fade/dựng ải: không Pause, không chết.</summary>
        public bool Transitioning { get; private set; }
        public int BiomeCount => catalog != null ? catalog.Count : 1;

        /// <summary>Qua Portal ải cuối (<see cref="RunState.Won"/> = true). <see cref="GameFlowController"/> chốt thưởng.</summary>
        public event Action RunWon;

        private void Awake()
        {
            balance = GameContext.Balance;
            var request = RunLauncher.TryConsume(out var pending) ? pending : new RunRequest(0, RunLauncher.NewSeed());
            var seed = debugSeed >= 0 ? debugSeed : request.Seed;
            Run = new RunState(request.BiomeIndex, seed, balance != null ? balance.stagesPerRun : 4,
                balance != null ? BuffRules.FromBalance(balance) : default);
            Biome = catalog != null ? catalog.Get(Run.BiomeIndex) : null;
            Debug.Log($"[RunDirector] Run mới: biome {Run.BiomeIndex} ({(Biome != null ? Biome.biomeId : "?")}), seed {Run.Seed}.");
        }

        private void OnEnable() => GameEvents.PortalReached += OnPortalReached;

        private void OnDisable() => GameEvents.PortalReached -= OnPortalReached;

        private void Start() => StartCoroutine(StageRoutine(first: true));

        private void Update()
        {
            if (Transitioning || Stage == null || life == null || life.IsDead) return;
            var height = life.transform.position.y - Stage.PlayerStart.y;
            if (height <= bestHeight) return;
            bestHeight = Mathf.Min(height, Framing.TargetHeight);
            if (bestHeight - lastRaisedHeight < ProgressStep && bestHeight < Framing.TargetHeight) return;
            lastRaisedHeight = bestHeight;
            GameEvents.RaiseHeightProgressChanged(bestHeight, Framing.TargetHeight);
        }

        private float FadeSeconds => balance != null ? balance.stageFadeSeconds : 0.35f;

        private void OnPortalReached()
        {
            if (Transitioning || Run == null || Run.Finished || life.IsDead) return;
            Transitioning = true;
            launcher.InputEnabled = false;
            life.Freeze();
            TimeScaleService.ClearSlowMo();

            var hasNext = Run.CompleteStage(session.Coins, session.Score.Total);
            // Điểm/coin ải vừa qua đã cộng vào RunState: session chuyển sang "tổng run" ngay để không tính hai lần.
            session.BeginStage(Run.CompletedCoins, Run.CompletedScore);
            if (hasNext) StartCoroutine(StageRoutine(first: false));
            else RunWon?.Invoke();
        }

        private IEnumerator StageRoutine(bool first)
        {
            Transitioning = true;
            launcher.InputEnabled = false;
            if (fader != null)
            {
                if (first) fader.SetBlack(true);
                else yield return fader.FadeOut(FadeSeconds);
            }

            if (!BuildCurrentStage())
            {
                Debug.LogError("[RunDirector] Không dựng được ải – giữ màn đen. Kiểm tra ChunkPool / BiomeCatalog.", this);
                yield break;
            }

            if (fader != null) yield return fader.FadeIn(FadeSeconds);
            launcher.InputEnabled = true;
            Transitioning = false;
        }

        private bool BuildCurrentStage()
        {
            if (builder == null || chunkPool == null || Biome == null || balance == null) return false;

            var type = Run.CurrentStageType;
            var rules = GenerationRules.FromBalance(balance, type);
            StageLayout layout = null;
            for (var attempt = 0; attempt < MaxGenerateAttempts; attempt++)
            {
                // Lần đầu dùng đúng seed ải (tái lập được); thất bại thì thử seed con khác.
                var seed = attempt == 0 ? Run.CurrentStageSeed : SeededRandom.SubSeed(Run.CurrentStageSeed, attempt);
                layout = StageGenerator.Generate(chunkPool.chunks, type, Run.BiomeIndex, rules, seed);
                if (layout.Errors.Count == 0) break;
                Debug.LogWarning($"[RunDirector] Sinh ải {type} thất bại (lần {attempt + 1}): {string.Join("; ", layout.Errors)}");
            }
            if (layout == null || layout.Errors.Count > 0) return false;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            foreach (var error in StageLayoutValidator.Validate(layout, rules))
                Debug.LogError($"[RunDirector] Ải {type} seed {layout.Seed}: {error}", this);
#endif

            Stage = builder.Build(layout, Biome);
            Framing = StageFraming.For(Stage, type == StageType.Boss ? BossTopAbovePortal() : StageFraming.TopAbovePortal);

            life.ResetForStage(Stage.PlayerStart);
            launcher.ResetForStage();
            respawn.ResetForStage(Stage.PlayerStart);
            session.BeginStage(Run.CompletedCoins, Run.CompletedScore);
            ApplyFraming();
            if (cameraRig != null)
            {
                cameraRig.SetPlayerScreenY(type == StageType.Boss ? balance.bossPlayerScreenY : (float?)null);
                cameraRig.Warp();
            }
            if (type == StageType.Boss) SpawnBoss();

            bestHeight = 0f;
            lastRaisedHeight = 0f;
            GameEvents.RaiseStageStarted(Run.StageIndex, Run.StageCount, type, Run.BiomeIndex);
            GameEvents.RaiseStageHeightsConfigured(Framing.TargetHeight, CheckpointHeights());
            GameEvents.RaiseHeightProgressChanged(0f, Framing.TargetHeight);
            return true;
        }

        /// <summary>
        /// Khoảng từ Portal tới mép trên camera ở ải Boss: HUD + thân boss (đã co theo bossWidthRatio) + khoảng trống Portal–đáy boss,
        /// để boss treo trên Portal mà không che. Không có prefab boss → khoảng mặc định.
        /// </summary>
        private float BossTopAbovePortal()
        {
            var prefab = Biome != null && Biome.boss != null ? Biome.boss.prefab : null;
            var controller = prefab != null ? prefab.GetComponent<BossController>() : null;
            if (controller == null) return StageFraming.TopAbovePortal;
            var aspect = Screen.height > 0 ? (float)Screen.width / Screen.height : 9f / 16f;
            var viewHeight = 2f * CameraFraming.OrthoSize(balance.levelWidth, balance.cameraWidthMargin, aspect);
            return BossLayout.TopAbovePortal(viewHeight, balance.bossHudReserveRatio, controller.ScaledHeight(balance), balance.bossPortalClearance);
        }

        /// <summary>Ải Boss: dựng boss dưới StageRoot (bị huỷ cùng ải). Boss chưa có prefab (Bat_King/Lava_Golem – Phiên 4b) → ải chạy như Hybrid.</summary>
        private void SpawnBoss()
        {
            var definition = Biome.boss;
            var data = definition != null ? balance.GetBoss(definition.bossId) : null;
            if (definition == null || definition.prefab == null || data == null)
            {
                Debug.LogWarning($"[RunDirector] Boss '{(definition != null ? definition.bossId : "?")}' chưa có prefab/số liệu (Phiên 4b) – ải Boss chạy như Hybrid.");
                return;
            }
            var cam = Camera.main;
            var boss = Instantiate(definition.prefab, Stage.PlayerStart, Quaternion.identity, builder.Root).GetComponent<BossController>();
            if (boss == null)
            {
                Debug.LogError($"[RunDirector] Prefab boss '{definition.bossId}' thiếu BossController.", this);
                return;
            }
            boss.Initialize(definition, data, balance, life, cam, Stage.PlayerStart.y, Framing.TargetHeight);
        }

        private float[] CheckpointHeights()
        {
            var heights = new float[Stage.Checkpoints.Count];
            for (var i = 0; i < heights.Length; i++) heights[i] = Stage.Checkpoints[i].y - Stage.PlayerStart.y;
            return heights;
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
                // KillZone chỉ còn là lưới an toàn dưới sàn xuất phát, thấp hơn đường rơi vực của camera (#41) một lề.
                var margin = balance != null ? balance.cameraFallMargin : 0f;
                killZone.position = new Vector3(p.x, Framing.KillZoneY - margin, p.z);
            }
        }
    }
}
