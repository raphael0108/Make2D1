using Poinpy.Core;

namespace Poinpy.Gameplay
{
    public enum DeathDecision
    {
        /// <summary>Chưa tính là đội thua (vd. Co-op: một người gục, người kia còn chơi).</summary>
        Ignore,
        /// <summary>Cả đội thua: mở mạng dự phòng / bảng Hồi sinh.</summary>
        TeamDown,
    }

    /// <summary>Quyết định một người chết có làm cả đội thua không. Solo: luôn có (<see cref="SoloDeathPolicy"/>).</summary>
    public interface IDeathPolicy
    {
        DeathDecision Decide(PlayerRoster roster, PlayerHandle died, DeathCause cause);
    }

    /// <summary>Solo: người duy nhất chết = mở bảng hồi sinh như cũ.</summary>
    public sealed class SoloDeathPolicy : IDeathPolicy
    {
        public static readonly SoloDeathPolicy Instance = new SoloDeathPolicy();

        public DeathDecision Decide(PlayerRoster roster, PlayerHandle died, DeathCause cause) => DeathDecision.TeamDown;
    }
}
