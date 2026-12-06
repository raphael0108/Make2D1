namespace Poinpy.Run
{
    /// <summary>12 bước của Intro Stage (PHASE4_PLAN §4). Giá trị = chỉ số bước. Ngắm + Phóng đã gộp thành <see cref="Launch"/>; Fruit/Combo là thẻ ghi chú.</summary>
    public enum TutorialStepId
    {
        Welcome = 0,
        Launch = 1,
        Charges = 2,
        WallBounce = 3,
        Dive = 4,
        Fruit = 5,
        Combo = 6,
        Stomp = 7,
        Hazard = 8,
        Buff = 9,
        Portal = 10,
        Complete = 11
    }
}
