using Poinpy.Core;
using Poinpy.Gameplay;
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
    }

    /// <summary>
    /// Điều phối luồng ải Solo: Playing / Paused / Reviving / GameOver (GDD §7). Đóng băng game qua
    /// <see cref="TimeScaleService"/>; đếm ngược hồi sinh và quảng cáo dùng thời gian thật.
    /// Mọi lối kết thúc ải chốt coin đúng một lần theo #22 qua <see cref="RunRewards"/>.
    /// </summary>
    public class GameFlowController : MonoBehaviour
    {
        [SerializeField] private PlayerLife life;
        [SerializeField] private RespawnService respawn;
        [SerializeField] private StageSession session;
        [SerializeField] private HudView hud;
        [SerializeField] private PausePanel pausePanel;
        [SerializeField] private RevivePanel revivePanel;
        [SerializeField] private GameOverPanel gameOverPanel;
        [SerializeField] private FakeRewardedAd ads;

        private readonly RunRewards rewards = new RunRewards();
        private IRewardedAdService adService;
        private GameBalance balance;
        private float reviveElapsed;
        private int adRevivesUsed;

        public GameFlowState State { get; private set; } = GameFlowState.Playing;

        private void Awake()
        {
            adService = ads;
        }

        private void Start()
        {
            balance = GameContext.Balance;
            ApplyPanels();
        }

        private void OnEnable()
        {
            life.Died += OnPlayerDied;
            hud.PauseClicked += Pause;
            pausePanel.ResumeClicked += Resume;
            pausePanel.RestartClicked += Restart;
            pausePanel.HomeClicked += GoHome;
            revivePanel.ReviveClicked += OnReviveClicked;
            revivePanel.RestartClicked += Restart;
            revivePanel.HomeClicked += GoHome;
            gameOverPanel.RestartClicked += Restart;
            gameOverPanel.HomeClicked += GoHome;
        }

        private void OnDisable()
        {
            life.Died -= OnPlayerDied;
            hud.PauseClicked -= Pause;
            pausePanel.ResumeClicked -= Resume;
            pausePanel.RestartClicked -= Restart;
            pausePanel.HomeClicked -= GoHome;
            revivePanel.ReviveClicked -= OnReviveClicked;
            revivePanel.RestartClicked -= Restart;
            revivePanel.HomeClicked -= GoHome;
            gameOverPanel.RestartClicked -= Restart;
            gameOverPanel.HomeClicked -= GoHome;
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
                else if (State == GameFlowState.Paused) Resume();
            }

            if (State == GameFlowState.Reviving) TickReviveCountdown();
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void LateUpdate()
        {
            var visible = (pausePanel.gameObject.activeSelf ? 1 : 0) + (revivePanel.gameObject.activeSelf ? 1 : 0)
                          + (gameOverPanel.gameObject.activeSelf ? 1 : 0);
            if (visible > 1) Debug.LogError($"[GameFlow] {visible} panel đang hiện cùng lúc (trạng thái {State}) – chỉ được một.", this);
        }
#endif

        /// <summary>Mỗi trạng thái chỉ hiện đúng một panel (Playing = không panel). Gọi sau mỗi lần đổi <see cref="State"/>.</summary>
        private void ApplyPanels()
        {
            SetActive(pausePanel.gameObject, State == GameFlowState.Paused);
            SetActive(revivePanel.gameObject, State == GameFlowState.Reviving);
            SetActive(gameOverPanel.gameObject, State == GameFlowState.GameOver);
            hud.SetInteractable(State == GameFlowState.Playing); // Pause/Hồi sinh/Game Over: nút Pause HUD không bấm được
        }

        private static void SetActive(GameObject go, bool active)
        {
            if (go.activeSelf != active) go.SetActive(active);
        }

        // ---------- Pause ----------

        private void Pause()
        {
            if (State != GameFlowState.Playing) return;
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

        private void OnPlayerDied(DeathCause cause)
        {
            if (State != GameFlowState.Playing) return;
            State = GameFlowState.Reviving;
            reviveElapsed = 0f;
            TimeScaleService.ClearSlowMo();
            TimeScaleService.SetPaused(true);

            var maxAdRevives = balance != null ? balance.adRevivesPerStage : 1;
            var alpha = balance != null
                ? ReviveRules.OverlayAlpha(balance.reviveOverlayAlpha, balance.reviveOverlayAlphaMin, balance.reviveOverlayAlphaMax)
                : 0.6f;
            ApplyPanels();
            revivePanel.Show(cause, adService != null && ReviveRules.CanOfferAdRevive(adRevivesUsed, maxAdRevives), alpha);
            revivePanel.SetCountdown(ReviveCountdownSeconds);
        }

        private float ReviveCountdownSeconds => balance != null ? balance.reviveCountdownSeconds : 5f;

        private void TickReviveCountdown()
        {
            if (adService != null && adService.IsShowing) return; // xem quảng cáo: tạm dừng đếm ngược

            reviveElapsed += Time.unscaledDeltaTime;
            revivePanel.SetCountdown(ReviveRules.Remaining(ReviveCountdownSeconds, reviveElapsed));
            if (ReviveRules.IsExpired(ReviveCountdownSeconds, reviveElapsed)) ShowGameOver();
        }

        private void OnReviveClicked()
        {
            if (State != GameFlowState.Reviving || adService == null || adService.IsShowing) return;
            revivePanel.SetButtonsInteractable(false);
            adService.Show(onRewarded: DoRevive, onFailed: () =>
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
            life.RespawnAt(respawn.Point, balance != null ? balance.reviveInvulnerableSeconds : 2f);
        }

        // ---------- Game Over / rời ải ----------

        private void ShowGameOver()
        {
            if (State == GameFlowState.GameOver) return;
            State = GameFlowState.GameOver;
            var coins = SettleCoins();
            ApplyPanels();
            gameOverPanel.Show(session.Score.DisplayScore, coins);
        }

        private void Restart() => Leave(SceneId.Game);

        private void GoHome() => Leave(SceneId.Hub);

        private void Leave(SceneId target)
        {
            SettleCoins();
            TimeScaleService.SetPaused(false);
            TimeScaleService.ClearSlowMo();
            SceneLoader.Load(target);
        }

        /// <summary>Chốt coin (#22) đúng một lần; gọi lại trả về số đã nhận.</summary>
        private int SettleCoins()
        {
            if (rewards.Settled) return rewards.CoinsAwarded;

            var ppc = balance != null ? balance.pointsPerFruitCoin : 100;
            if (rewards.TrySettleLoss(session.Coins, session.Score.Total, EquippedSkinCoinBonus(), ppc, out var coins)
                && SaveSystem.Instance != null)
                SaveSystem.Instance.AddCoins(coins);
            return rewards.CoinsAwarded;
        }

        /// <summary>Buff coin theo độ hiếm skin đang mặc; không có save/balance (Play thẳng scene Game) → 0.</summary>
        private float EquippedSkinCoinBonus()
        {
            var save = SaveSystem.Instance;
            if (balance == null || save == null) return 0f;
            return balance.TryGetSkinRarity(save.Data.equippedSkin, out var rarity)
                ? balance.GetSkinBuff(rarity).coinBonus
                : 0f;
        }
    }
}
