using System;
using Poinpy.Core;

namespace Poinpy.Gameplay
{
    /// <summary>Số điểm GDD §4 + #16, #17, #20 (lấy từ <see cref="GameBalance"/>).</summary>
    [Serializable]
    public readonly struct ScoreRules
    {
        public readonly int FruitPoints;
        public readonly int EnemyKillPoints;
        public readonly int BossKillPoints;
        public readonly bool BossKillAppliesCombo;
        public readonly int FruitCoinPoints;
        public readonly float HeightPointsPerUnit;

        public ScoreRules(int fruitPoints, int enemyKillPoints, int bossKillPoints, bool bossKillAppliesCombo,
            int fruitCoinPoints, float heightPointsPerUnit)
        {
            FruitPoints = fruitPoints;
            EnemyKillPoints = enemyKillPoints;
            BossKillPoints = bossKillPoints;
            BossKillAppliesCombo = bossKillAppliesCombo;
            FruitCoinPoints = fruitCoinPoints;
            HeightPointsPerUnit = heightPointsPerUnit;
        }

        public static ScoreRules FromBalance(GameBalance b) =>
            new ScoreRules(b.fruitPoints, b.enemyKillPoints, b.bossKillPoints, b.bossKillAppliesCombo,
                b.fruitCoinPoints, b.heightPointsPerUnit);
    }
}
