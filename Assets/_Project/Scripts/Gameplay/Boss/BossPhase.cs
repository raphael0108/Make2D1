namespace Poinpy.Gameplay
{
    /// <summary>Pha trong chu kỳ boss: nghỉ → cảnh báo → đòn thật → hồi sức (điểm yếu lộ).</summary>
    public enum BossPhase
    {
        Idle,
        Telegraph,
        Attack,
        Recover,
    }
}
