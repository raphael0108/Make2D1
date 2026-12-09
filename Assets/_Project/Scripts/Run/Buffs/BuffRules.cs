using Poinpy.Core;

namespace Poinpy.Run
{
    /// <summary>Độ lớn buff roguelike, chép từ <see cref="GameBalance"/> để lớp thuần không phụ thuộc asset.</summary>
    public readonly struct BuffRules
    {
        public readonly float LaunchHeightPerStack;
        public readonly float MagnetRadius;
        public readonly int ExtraLifePerStack;
        public readonly int ExtraLaunchPerStack;
        public readonly int ExtraLaunchCap;
        public readonly float CoinBonusPerStack;
        public readonly float RopeRangePerStack;
        /// <summary>Số lần chọn RopeRange tối đa (#75); mặc định không giới hạn cho code cũ.</summary>
        public readonly int RopeRangeCap;

        public BuffRules(float launchHeightPerStack, float magnetRadius, int extraLifePerStack, int extraLaunchPerStack,
            int extraLaunchCap, float coinBonusPerStack, float ropeRangePerStack, int ropeRangeCap = int.MaxValue)
        {
            RopeRangeCap = ropeRangeCap;
            LaunchHeightPerStack = launchHeightPerStack;
            MagnetRadius = magnetRadius;
            ExtraLifePerStack = extraLifePerStack;
            ExtraLaunchPerStack = extraLaunchPerStack;
            ExtraLaunchCap = extraLaunchCap;
            CoinBonusPerStack = coinBonusPerStack;
            RopeRangePerStack = ropeRangePerStack;
        }

        public static BuffRules FromBalance(GameBalance b) => new BuffRules(
            b.roguelikeLaunchHeightBonus, b.roguelikeFruitMagnetRadius, b.roguelikeExtraLifeCount,
            b.roguelikeExtraLaunches, b.roguelikeExtraLaunchesCap, b.roguelikeCoinBonus, b.roguelikeRopeRangeBonus,
            b.coopRopeRangeStackCap);
    }
}
