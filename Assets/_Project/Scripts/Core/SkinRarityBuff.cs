using System;

namespace Poinpy.Core
{
    /// <summary>Buff đi kèm skin theo độ hiếm (GDD_v2 §6, §10 #10). Tỷ lệ dạng 0.05 = +5%.</summary>
    [Serializable]
    public class SkinRarityBuff
    {
        public Rarity rarity;
        public float coinBonus;
        public float launchForceBonus;
        public int extraAirLaunches;
        public int shieldsPerStage;

        public SkinRarityBuff(Rarity rarity, float coinBonus, float launchForceBonus, int extraAirLaunches, int shieldsPerStage)
        {
            this.rarity = rarity;
            this.coinBonus = coinBonus;
            this.launchForceBonus = launchForceBonus;
            this.extraAirLaunches = extraAirLaunches;
            this.shieldsPerStage = shieldsPerStage;
        }
    }
}
