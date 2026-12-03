namespace Poinpy.Run
{
    /// <summary>Loại marker trong chunk (người vẽ chunk đặt tay).</summary>
    public enum MarkerKind
    {
        /// <summary>Chỗ trống: SpawnResolver chọn quả / quái / bẫy theo tỷ lệ của ải (GDD §11).</summary>
        Slot = 0,
        Fruit = 1,
        Coin = 2,
        Enemy = 3,
        StaticHazard = 4,
        MovingHazard = 5,
        Checkpoint = 6,
        Portal = 7,
        PlayerStart = 8,
    }
}
