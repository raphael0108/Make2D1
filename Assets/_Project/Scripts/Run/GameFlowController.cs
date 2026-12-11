using Poinpy.Core;
using Poinpy.Gameplay;
using Poinpy.Meta;
using Poinpy.UI;
using UnityEngine;

namespace Poinpy.Run
{
    public enum GameFlowState
    {
        Playing,
        Paused,
        Reviving,
        GameOver,
        RunComplete,
    }

    /// <summary>
    /// Điều phối luồng Solo: Playing / Paused / Reviving / GameOver / RunComplete (GDD §7). Đóng băng game qua
    /// <see cref="TimeScaleService"/>; đếm ngược hồi sinh và quảng cáo dùng thời gian thật.
    /// Thưởng chốt đúng một lần trên TỔNG run qua <see cref="RunSettlement"/>: thắng (#21 ×2 + Huy hiệu) khi
    /// <see cref="RunDirector"/> báo qua Portal ải cuối; mọi lối thoát khác theo #22. Quảng cáo hồi sinh tính theo ải.
    /// </summary>
    public class GameFlowController : MonoBehaviour
    {
        [SerializeField] private PlayerLife life;
        [SerializeField] private RespawnService respawn;
        [SerializeField] private StageSession session;
        [SerializeField] private RunDirector director;
        [SerializeField] private SpeedRushClock speedRushClock;
        [SerializeField] private HudView hud;
        [SerializeField] private PausePanel pausePanel;
        [SerializeField] private RevivePanel revivePanel;
        [SerializeField] private GameOverPanel gameOverPanel;
        [SerializeField] private RunCompletePanel runCompletePanel;
        [SerializeField] private MockAdService ads;

        private PlayerRoster roster;
        private readonly System.Collections.Generic.List<(PlayerLife life, System.Action<DeathCause> handler)> deathHandlers =
            new System.Collections.Generic.List<(PlayerLife, System.Action<DeathCause>)>();

        private IRunRewards rewards = new RunRewards();
        /// <summary>Kết quả ghi sổ của run vừa chốt (hạng, kỷ lục mới) – panel Game Over / Kết quả đọc để hiện "Kỷ lục mới!".</summary>
        private RunRecordResult record = new RunRecordResult();
        private IAdService adService;
        private GameBalance balance;
        private float reviveElapsed;
        private int adRevivesUsed;
        private bool reviveCountdownRunning;

        public GameFlowState State { get; private set; } = GameFlowState.Playing;

        /// <summary>Người chơi của run; mặc định roster Solo quanh <c>life</c>. Gán trước khi component bật (OnEnable nối event Died của từng người).</summary>
        public PlayerRoster Roster
        {
            get => roster ??= PlayerRoster.Solo(life);
            set => roster = value;
        }

        /// <summary>Luật "ai chết thì đội thua". Solo: <see cref="SoloDeathPolicy"/> (chết = mở hồi sinh như cũ).</summary>
        public IDeathPolicy DeathPolicy { get; set; } = SoloDeathPolicy.Instance;

        /// <summary>Bộ chốt thưởng của run (Co-op thay bằng bộ chốt theo run id, Q9). Gán trước khi chốt.</summary>
        public IRunRewards Rewards { get => rewards; set => rewards = value ?? new RunRewards(); }

        /// <summary>false (Co-op, Q14): không ghi Xếp hạng; chỉ số/thành tựu của chủ máy vẫn tính.</summary>
        public bool RecordsLeaderboard { get; set; } = true;

        /// <summary>Số lần cứu bạn của run (Co-op); Solo luôn 0. Đưa vào kết quả run.</summary>
        public int RunRescues => session != null && session.Team != null ? session.Team.Rescues : 0;

        private void Awake()
        {
            roster ??= PlayerRoster.Solo(life);
            adService = AdServiceFactory.Resolve(ads);
        }

        private void Start()
        {
            balance = GameContext.Balance;
            adService?.LoadRewarded(); // tải trước để bảng Hồi sinh có sẵn quảng cáo
            ApplyPanels();
        }

        private void OnEnable()
        {
            foreach (var p in Roster.Players)
            {
                var handle = p;
                System.Action<DeathCause> handler = cause => OnPlayerDied(handle, cause);
                handle.Life.Died += handler;
                deathHandlers.Add((handle.Life, handler));
            }
            hud.PauseClicked += Pause;
            pausePanel.ResumeClicked += Resume;
            pausePanel.RestartClicked += Restart;
            pausePanel.HomeClicked += GoHome;
            revivePanel.ReviveClicked += OnReviveClicked;
            revivePanel.RestartClicked += Restart;
            revivePanel.HomeClicked += GoHome;
            gameOverPanel.RestartClicked += Restart;
            gameOverPanel.HomeClicked += GoHome;
            if (runCompletePanel != null)
            {
                runCompletePanel.RestartClicked += Restart;
                runCompletePanel.HomeClicked += GoHome;
            }
            if (director != null) director.RunWon += OnRunWon;
            GameEvents.StageStarted += OnStageStarted;
        }

        private void OnDisable()
        {
            foreach (var (l, handler) in deathHandlers) l.Died -= handler;
            deathHandlers.Clear();
            hud.PauseClicked -= Pause;
            pausePanel.ResumeClicked -= Resume;
            pausePanel.RestartClicked -= Restart;
            pausePanel.HomeClicked -= GoHome;
            revivePanel.ReviveClicked -= OnReviveClicked;
            revivePanel.RestartClicked -= Restart;
            revivePanel.HomeClicked -= GoHome;
            gameOverPanel.RestartClicked -= Restart;
            gameOverPanel.HomeClicked -= GoHome;
            if (runCompletePanel != null)
            {
                runCompletePanel.RestartClicked -= Restart;
                runCompletePanel.HomeClicked -= GoHome;
            }
            if (director != null) director.RunWon -= OnRunWon;
            GameEvents.StageStarted -= OnStageStarted;
        }

        private void OnDestroy()
        {
            TimeScaleService.SetPaused(false);
            TimeScaleService.ClearSlowMo();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) // Back trên Android cũng là Escape
            {
                if (State == GameFlowState.Playing) Pause();
                else if (State == GameFlowState.Paused && !pausePanel.CloseSettings()) Resume(); // Back: Cài đặt đóng trước, rồi mới Tiếp tục
            }

            if (State == GameFlowState.Reviving) TickReviveCountdown();
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void LateUpdate()
        {
            var visible = (pausePanel.gameObject.activeSelf ? 1 : 0) + (revivePanel.gameObject.activeSelf ? 1 : 0)
                          + (gameOverPanel.gameObject.activeSelf ? 1 : 0)
                          + (runCompletePanel != null && runCompletePanel.gameObject.activeSelf ? 1 : 0);
            if (visible > 1) Debug.LogError($"[GameFlow] {visible} panel đang hiện cùng lúc (trạng thái {State}) – chỉ được một.", this);
        }
#endif

        private bool Transitioning => director != null && director.Transitioning;

        /// <summary>Mỗi trạng thái chỉ hiện đúng một panel (Playing = không panel). Gọi sau mỗi lần đổi <see cref="State"/>.</summary>
        private void ApplyPanels()
        {
            SetActive(pausePanel.gameObject, State == GameFlowState.Paused);
            SetActive(revivePanel.gameObject, State == GameFlowState.Reviving);
            SetActive(gameOverPanel.gameObject, State == GameFlowState.GameOver);
            if (runCompletePanel != null) SetActive(runCompletePanel.gameObject, State == GameFlowState.RunComplete);
            hud.SetInteractable(State == GameFlowState.Playing); // panel đang mở: nút Pause HUD không bấm được
        }

        private static void SetActive(GameObject go, bool active)
        {
            if (go.activeSelf != active) go.SetActive(active);
        }

        /// <summary>Quảng cáo hồi sinh tính cho cả run (#23): chỉ reset khi run mới bắt đầu (ải đầu), không reset khi sang ải.</summary>
        private void OnStageStarted(int index, int total, StageType type, int biome)
        {
            if (index == 0) adRevivesUsed = 0;
        }

        // ---------- Pause ----------

        private void Pause()
        {
            if (State != GameFlowState.Playing || Transitioning) return;
            State = GameFlowState.Paused;
            TimeScaleService.SetPaused(true);
            ApplyPanels();
        }

        private void Resume()
        {
            if (State != GameFlowState.Paused) return;
            State = GameFlowState.Playing;
            ApplyPanels();
            TimeScaleService.SetPaused(false);
        }

        // ---------- Chết → hồi sinh ----------

        private void OnPlayerDied(PlayerHandle who, DeathCause cause)
        {
            if (State != GameFlowState.Playing) return;
            if (DeathPolicy.Decide(Roster, who, cause) != DeathDecision.TeamDown) return;
            // Mạng dự phòng (#11) dùng trước: tự hồi, không mở bảng, không tính vào lượt quảng cáo của ải.
            if (director != null && director.TryUseExtraLife())
            {
                TimeScaleService.ClearSlowMo();
                StartCoroutine(AutoRevive());
                return;
            }
            State = GameFlowState.Reviving;
            reviveElapsed = 0f;
            TimeScaleService.ClearSlowMo();
            TimeScaleService.SetPaused(true);

            var maxAdRevives = balance != null ? balance.adRevivesPerRun : 1;
            var alpha = balance != null
                ? ReviveRules.OverlayAlpha(balance.reviveOverlayAlpha, balance.reviveOverlayAlphaMin, balance.reviveOverlayAlphaMax)
                : 0.6f;
            ApplyPanels();
            adService?.LoadRewarded();
            var adOffered = adService != null && ReviveRules.CanOfferAdRevive(adRevivesUsed, maxAdRevives);
            reviveCountdownRunning = adOffered; // hết lượt quảng cáo: không đếm (kể cả ngầm), popup chờ người chơi chọn
            revivePanel.Show(cause, adOffered, alpha, adService != null && adService.IsRewardedReady);
            revivePanel.SetCountdown(ReviveCountdownSeconds, ReviveCountdownSeconds);
        }

        private float ReviveCountdownSeconds => balance != null ? balance.reviveCountdownSeconds : 5f;

        private void TickReviveCountdown()
        {
            if (!reviveCountdownRunning) return;
            if (adService != null && adService.IsShowing) return; // xem quảng cáo: tạm dừng đếm ngược

            reviveElapsed += Time.unscaledDeltaTime;
            revivePanel.SetCountdown(ReviveRules.Remaining(ReviveCountdownSeconds, reviveElapsed), ReviveCountdownSeconds);
            if (adService != null) revivePanel.SetAdReady(adService.IsRewardedReady); // Q12: chưa sẵn sàng → nút mờ, đếm ngược vẫn chạy
            if (ReviveRules.IsExpired(ReviveCountdownSeconds, reviveElapsed)) ShowGameOver();
        }

        private void OnReviveClicked()
        {
            if (State != GameFlowState.Reviving || adService == null || adService.IsShowing || !adService.IsRewardedReady) return;
            revivePanel.SetButtonsInteractable(false);
            // Lượt quảng cáo của run chỉ bị trừ trong DoRevive (xem đủ). Lỗi / đóng giữa chừng → quay lại bảng, không mất lượt, đếm ngược tiếp.
            adService.ShowRewarded(onRewarded: DoRevive, onFailed: () =>
            {
                if (State == GameFlowState.Reviving) revivePanel.SetButtonsInteractable(true);
            });
        }

        private void DoRevive()
        {
            if (State != GameFlowState.Reviving) return;
            adRevivesUsed++;
            State = GameFlowState.Playing;
            ApplyPanels();
            TimeScaleService.SetPaused(false);
            RespawnAfterDeath();
        }

        /// <summary>Hết khung hình chết (event Died còn đang chạy) rồi mới hồi sinh bằng mạng dự phòng.</summary>
        private System.Collections.IEnumerator AutoRevive()
        {
            yield return null;
            if (State == GameFlowState.Playing && Roster.AnyDead) RespawnAfterDeath();
        }

        private void RespawnAfterDeath()
        {
            // Hết giờ Speed Rush (#18): hồi sinh = +15s tại chỗ, không lùi về checkpoint. Còn lại: checkpoint gần nhất, bất tử vài giây.
            var lead = Roster.Primary.Life;
            var timeUp = lead.LastCause == DeathCause.TimeUp;
            if (timeUp && speedRushClock != null) speedRushClock.ExtendAfterAd();
            var point = timeUp ? lead.transform.position : respawn.Point;
            var invulnerable = balance != null ? balance.reviveInvulnerableSeconds : 2f;
            foreach (var p in Roster.Players) p.Life.RespawnAt(point, invulnerable);
        }

        // ---------- Thắng run ----------

        private void OnRunWon()
        {
            if (State == GameFlowState.GameOver || State == GameFlowState.RunComplete) return;
            State = GameFlowState.RunComplete;
            TimeScaleService.ClearSlowMo();
            TimeScaleService.SetPaused(true);
            Settle(out var coins, out var badges);
            ApplyPanels();
            GameEvents.RaiseRunEnded(true);
            if (runCompletePanel != null) runCompletePanel.Show(session.RunDisplayScore, coins, badges, record.NewRecord);
            else Leave(SceneId.Hub); // scene cũ chưa có panel: về sảnh, thưởng đã chốt
        }

        // ---------- Game Over / rời run ----------

        private void ShowGameOver()
        {
            if (State == GameFlowState.GameOver) return;
            State = GameFlowState.GameOver;
            Settle(out var coins, out _);
            ApplyPanels();
            GameEvents.RaiseRunEnded(false);
            gameOverPanel.Show(session.RunDisplayScore, coins, record.NewRecord);
        }

        /// <summary>
        /// Chơi lại: thua/thoát giữa chừng → cả run, cùng biome, seed mới (Q11); sau khi thắng → run mới chọn biome theo #28.
        /// </summary>
        private void Restart()
        {
            var run = director != null ? director.Run : null;
            var sameBiome = run != null && !run.Won ? run.BiomeIndex : (int?)null;
            Leave(CoopLaunchIntent.RunScene, () => RunLauncher.Begin(balance, biomeIndex: sameBiome));
        }

        private void GoHome() => Leave(SceneId.Hub);

        private void Leave(SceneId target, System.Action beforeLoad = null)
        {
            Settle(out _, out _);
            TimeScaleService.SetPaused(false);
            TimeScaleService.ClearSlowMo();
            beforeLoad?.Invoke();
            SceneLoader.Load(target);
        }

        /// <summary>Chốt thưởng run đúng một lần; gọi lại trả về số đã nhận.</summary>
        private void Settle(out int coins, out int badges)
        {
            coins = rewards.CoinsAwarded;
            badges = rewards.BadgesAwarded;
            if (rewards.Settled) return;

            var run = director != null ? director.Run : null;
            if (run == null)
            {
                // Scene cũ không có RunDirector: chốt #22 trên ải hiện tại như Phase 1.
                if (rewards.TrySettleLoss(session.Coins, session.StageScoreTotal, EquippedSkinCoinBonus(), PointsPerFruitCoin, out coins)
                    && SaveSystem.Instance != null)
                    SaveSystem.Instance.AddCoins(coins);
                return;
            }

            if (!run.Won) run.Fail();
            if (!RunSettlement.TrySettle(rewards, run, session.Coins, session.StageScoreTotal, EquippedSkinCoinBonus(),
                    PointsPerFruitCoin, balance != null ? balance.fullRunCoinMultiplier : 2f,
                    balance != null ? balance.badgesPerFullRun : 1, out coins, out badges))
                return;

            var save = SaveSystem.Instance;
            if (save == null) return;
            if (run.Won)
                save.RecordRunWon(coins, badges,
                    BiomeProgress.OnRunWon(run.BiomeIndex, save.Data.unlockedBiomeCount, director.BiomeCount));
            else
                save.AddCoins(coins);

            // 7i: ghi sổ run (chỉ số, bảng xếp hạng, thành tựu) – cùng chỗ chốt coin nên đúng một lần mỗi run, mọi lối thoát.
            var service = AchievementService.Instance;
            if (service != null)
                record = service.RecordRunEnd(new RunSummary(session.RunDisplayScore, run.BiomeIndex, run.Won,
                    !string.IsNullOrEmpty(run.Skin.SkinId) ? run.Skin.SkinId : save.Data.equippedSkin, RecordsLeaderboard));
        }

        private int PointsPerFruitCoin => balance != null ? balance.pointsPerFruitCoin : 100;

        /// <summary>Buff coin theo độ hiếm skin đang mặc; không có save/balance (Play thẳng scene Game) → 0.</summary>
        private float EquippedSkinCoinBonus()
        {
            // Có run: dùng loadout chụp lúc bắt đầu (không đọc lại save lúc chốt).
            if (director != null && director.Run != null && director.Run.Skin.SkinId != null) return director.Run.Skin.CoinBonus;
            var save = SaveSystem.Instance;
            if (balance == null || save == null) return 0f;
            return balance.TryGetSkinRarity(save.Data.equippedSkin, out var rarity)
                ? balance.GetSkinBuff(rarity).coinBonus
                : 0f;
        }
    }
}
