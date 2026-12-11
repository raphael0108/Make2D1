using Poinpy.Core;
using Poinpy.Gameplay;
using UnityEngine;

namespace Poinpy.Run
{
    /// <summary>
    /// Trạng thái điểm của một ải: nối event gameplay vào <see cref="ComboTracker"/> / <see cref="ScoreCalculator"/>
    /// rồi phát <see cref="GameEvents.ScoreChanged"/>, <see cref="GameEvents.ComboChanged"/>,
    /// <see cref="GameEvents.StageCoinsChanged"/> cho HUD. Solo = một bộ combo/điểm; Co-op (<see cref="ConfigurePlayers"/>) = mỗi người một bộ,
    /// điểm ải của đội do <see cref="ITeamScoring"/> gộp.
    /// </summary>
    public class StageSession : MonoBehaviour
    {
        [SerializeField] private Transform player;

        private PlayerRoster roster;
        private ComboTracker[] combos;
        private ScoreCalculator[] scores;
        private float[] startYs;
        private int carriedCoins;
        private double carriedScore;

        /// <summary>Combo của người chính (Solo: duy nhất). Co-op: mỗi người một combo, xem <see cref="ComboOf"/>.</summary>
        public ComboTracker Combo => Ensure()[0];
        /// <summary>Điểm ải của người chính (Solo: điểm ải). Điểm ải của cả đội: <see cref="StageScoreTotal"/>.</summary>
        public ScoreCalculator Score { get { Ensure(); return scores[0]; } }
        public int PlayerCount => Ensure().Length;
        public ComboTracker ComboOf(int index) => Ensure()[index];
        public ScoreCalculator ScoreOf(int index) { Ensure(); return scores[index]; }
        /// <summary>Luật gộp điểm nhiều người; null = Solo.</summary>
        public ITeamScoring Team { get; private set; }
        /// <summary>Coin nhặt trong ải hiện tại (cả đội).</summary>
        public int Coins { get; private set; }
        public Transform PlayerTransform => player;

        /// <summary>Người chơi của ải; Solo: độ cao theo người chính. Mặc định: roster Solo quanh <c>player</c>.</summary>
        public PlayerRoster Roster
        {
            get => roster ??= PlayerRoster.Solo(player != null ? player.GetComponent<PlayerLife>() : null);
            set => roster = value;
        }

        private Transform HeightSource => Roster.Primary != null ? Roster.Primary.Transform : player;

        /// <summary>Điểm ải hiện tại: Solo = điểm người chơi; Co-op = điểm đội (tổng điểm riêng × hệ số cứu).</summary>
        public double StageScoreTotal
        {
            get
            {
                Ensure();
                if (Team == null) return scores[0].Total;
                var parts = new double[scores.Length];
                for (var i = 0; i < parts.Length; i++) parts[i] = scores[i].Total;
                return Team.Combine(parts);
            }
        }

        /// <summary>Điểm hiển thị = tổng run (các ải đã qua + ải này, Q10).</summary>
        public int RunDisplayScore => (int)System.Math.Floor(carriedScore + StageScoreTotal + 1e-6);
        public int RunCoins => carriedCoins + Coins;

        /// <summary>
        /// Bật chấm điểm riêng từng người (Co-op): <paramref name="count"/> bộ combo + điểm, độ cao mỗi người tính từ chỗ xuất phát của mình.
        /// Gọi ở Awake của Bootstrap (trước <c>OnEnable</c>/<c>Start</c> của session nếu được).
        /// </summary>
        public void ConfigurePlayers(int count, ITeamScoring team)
        {
            var enabled = isActiveAndEnabled && combos != null;
            if (enabled) combos[0].Changed -= GameEvents.RaiseComboChanged;
            Build(Mathf.Max(1, count));
            Team = count > 1 ? team : null;
            if (enabled) combos[0].Changed += GameEvents.RaiseComboChanged;
        }

        private void Awake() => Ensure();

        private ComboTracker[] Ensure()
        {
            if (combos == null) Build(1);
            return combos;
        }

        private void Build(int count)
        {
            var balance = GameContext.Balance;
            combos = new ComboTracker[count];
            scores = new ScoreCalculator[count];
            startYs = new float[count];
            for (var i = 0; i < count; i++)
            {
                combos[i] = new ComboTracker(ComboRules.FromBalance(balance));
                scores[i] = new ScoreCalculator(ScoreRules.FromBalance(balance));
            }
        }

        private Transform HeightOf(int index) =>
            index == 0 ? HeightSource : (index < Roster.Count ? Roster.Players[index].Transform : null);

        private void MarkStartHeights()
        {
            for (var i = 0; i < startYs.Length; i++)
            {
                var t = HeightOf(i);
                if (t != null) startYs[i] = t.position.y;
            }
        }

        private void Start()
        {
            MarkStartHeights();
            RaiseAll();
        }

        private void RaiseAll()
        {
            GameEvents.RaiseScoreChanged(RunDisplayScore);
            GameEvents.RaiseComboChanged(Combo.Count, Combo.Multiplier);
            GameEvents.RaiseStageCoinsChanged(RunCoins);
        }

        private void OnEnable()
        {
            Ensure()[0].Changed += GameEvents.RaiseComboChanged;
            GameEvents.PlayerLaunchedIndexed += OnLaunched;
            GameEvents.PlayerLandedIndexed += OnComboBreak;
            GameEvents.PlayerRespawnedIndexed += OnComboBreak;
            GameEvents.FruitCollectedIndexed += OnFruit;
            GameEvents.EnemyKilledIndexed += OnEnemyKilled;
            GameEvents.CoinCollectedIndexed += OnCoin;
        }

        private void OnDisable()
        {
            if (combos != null) combos[0].Changed -= GameEvents.RaiseComboChanged;
            GameEvents.PlayerLaunchedIndexed -= OnLaunched;
            GameEvents.PlayerLandedIndexed -= OnComboBreak;
            GameEvents.PlayerRespawnedIndexed -= OnComboBreak;
            GameEvents.FruitCollectedIndexed -= OnFruit;
            GameEvents.EnemyKilledIndexed -= OnEnemyKilled;
            GameEvents.CoinCollectedIndexed -= OnCoin;
        }

        private void Update()
        {
            var changed = false;
            for (var i = 0; i < scores.Length; i++)
            {
                var source = HeightOf(i);
                if (source != null && scores[i].UpdateHeight(source.position.y - startYs[i])) changed = true;
            }
            if (changed) GameEvents.RaiseScoreChanged(RunDisplayScore);
        }

        /// <summary>
        /// Ải mới: điểm/coin/combo ải về 0, độ cao tính lại từ vị trí player hiện tại.
        /// <paramref name="runCoins"/>/<paramref name="runScore"/> = tổng các ải đã qua (để HUD hiện tổng run).
        /// </summary>
        public void BeginStage(int runCoins = 0, double runScore = 0d)
        {
            Ensure();
            var balance = GameContext.Balance;
            for (var i = 0; i < combos.Length; i++)
            {
                combos[i].Reset();
                scores[i] = new ScoreCalculator(ScoreRules.FromBalance(balance));
            }
            Coins = 0;
            carriedCoins = runCoins;
            carriedScore = runScore;
            MarkStartHeights();
            RaiseAll();
        }

        private bool Valid(int index) => index >= 0 && index < combos.Length;

        private void OnLaunched(int index, bool fromGround)
        {
            if (Valid(index)) combos[index].RegisterLaunch();
        }

        private void OnComboBreak(int index)
        {
            if (Valid(index)) combos[index].Reset();
        }

        private void OnFruit(int index, FruitType type, Vector3 position)
        {
            if (!Valid(index)) return;
            scores[index].AddFruit(combos[index].Multiplier);
            GameEvents.RaiseScoreChanged(RunDisplayScore);
        }

        private void OnEnemyKilled(int index, Vector3 position)
        {
            if (!Valid(index)) return;
            scores[index].AddEnemyKill(combos[index].Multiplier);
            GameEvents.RaiseScoreChanged(RunDisplayScore);
        }

        private void OnCoin(int index, Vector3 position)
        {
            if (!Valid(index)) return;
            Coins++;
            if (scores[index].AddFruitCoin() > 0d) GameEvents.RaiseScoreChanged(RunDisplayScore);
            GameEvents.RaiseStageCoinsChanged(RunCoins);
        }
    }
}
