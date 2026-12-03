namespace Poinpy.Run
{
    /// <summary>Loại hiệu ứng buff roguelike (GDD §7, #11, #30, #42–#44). Độ lớn nằm trong <c>GameBalance</c>.</summary>
    public enum BuffEffect
    {
        /// <summary>+units maxLaunchHeight (#42).</summary>
        LaunchHeight = 0,
        /// <summary>Trường hút quả + Fruit Coin (#44).</summary>
        FruitMagnet = 1,
        /// <summary>+1 mạng dự phòng (#11).</summary>
        ExtraLife = 2,
        /// <summary>+1 lượt phóng, tối đa +2 trong run (#43).</summary>
        ExtraLaunch = 3,
        /// <summary>+% coin cuối run, chỉ khi thắng (#44).</summary>
        CoinBonus = 4,
        /// <summary>+% phạm vi dây (chỉ Co-op).</summary>
        RopeRange = 5,
    }
}
