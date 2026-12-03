using Poinpy.Core;
using Poinpy.Gameplay;
using UnityEngine;

namespace Poinpy.Run
{
    /// <summary>
    /// Trạng thái điểm của một ải: nối event gameplay vào <see cref="ComboTracker"/> / <see cref="ScoreCalculator"/>
    /// rồi phát <see cref="GameEvents.ScoreChanged"/>, <see cref="GameEvents.ComboChanged"/>,
    /// <see cref="GameEvents.StageCoinsChanged"/> cho HUD.
    /// </summary>
    public class StageSession : MonoBehaviour
    {
        [SerializeField] private Transform player;

        private float startY;

        public ComboTracker Combo { get; private set; }
        public ScoreCalculator Score { get; private set; }
        public int Coins { get; private set; }
        public Transform PlayerTransform => player;

        private void Awake()
        {
            var balance = GameContext.Balance;
            Combo = new ComboTracker(ComboRules.FromBalance(balance));
            Score = new ScoreCalculator(ScoreRules.FromBalance(balance));
        }

        private void Start()
        {
            if (player != null) startY = player.position.y;
            GameEvents.RaiseScoreChanged(Score.DisplayScore);
            GameEvents.RaiseComboChanged(Combo.Count, Combo.Multiplier);
            GameEvents.RaiseStageCoinsChanged(Coins);
        }

        private void OnEnable()
        {
            Combo.Changed += GameEvents.RaiseComboChanged;
            GameEvents.PlayerLaunched += OnLaunched;
            GameEvents.PlayerLanded += OnComboBreak;
            GameEvents.PlayerRespawned += OnComboBreak;
            GameEvents.FruitCollected += OnFruit;
            GameEvents.EnemyKilled += OnEnemyKilled;
            GameEvents.CoinCollected += OnCoin;
        }

        private void OnDisable()
        {
            Combo.Changed -= GameEvents.RaiseComboChanged;
            GameEvents.PlayerLaunched -= OnLaunched;
            GameEvents.PlayerLanded -= OnComboBreak;
            GameEvents.PlayerRespawned -= OnComboBreak;
            GameEvents.FruitCollected -= OnFruit;
            GameEvents.EnemyKilled -= OnEnemyKilled;
            GameEvents.CoinCollected -= OnCoin;
        }

        private void Update()
        {
            if (player != null && Score.UpdateHeight(player.position.y - startY))
                GameEvents.RaiseScoreChanged(Score.DisplayScore);
        }

        /// <summary>Ải mới: điểm/coin/combo về 0, độ cao tính lại từ vị trí player hiện tại.</summary>
        public void BeginStage()
        {
            var balance = GameContext.Balance;
            Combo.Reset();
            Score = new ScoreCalculator(ScoreRules.FromBalance(balance));
            Coins = 0;
            if (player != null) startY = player.position.y;
            GameEvents.RaiseScoreChanged(Score.DisplayScore);
            GameEvents.RaiseComboChanged(Combo.Count, Combo.Multiplier);
            GameEvents.RaiseStageCoinsChanged(Coins);
        }

        private void OnLaunched(bool fromGround) => Combo.RegisterLaunch();

        private void OnComboBreak() => Combo.Reset();

        private void OnFruit(FruitType type, Vector3 position)
        {
            Score.AddFruit(Combo.Multiplier);
            GameEvents.RaiseScoreChanged(Score.DisplayScore);
        }

        private void OnEnemyKilled(Vector3 position)
        {
            Score.AddEnemyKill(Combo.Multiplier);
            GameEvents.RaiseScoreChanged(Score.DisplayScore);
        }

        private void OnCoin(Vector3 position)
        {
            Coins++;
            if (Score.AddFruitCoin() > 0d) GameEvents.RaiseScoreChanged(Score.DisplayScore);
            GameEvents.RaiseStageCoinsChanged(Coins);
        }
    }
}
