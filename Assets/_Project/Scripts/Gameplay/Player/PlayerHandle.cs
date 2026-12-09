using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>Một người chơi trong <see cref="PlayerRoster"/>: chỉ số (0 = P1) + các component chính. Launcher có thể null (scene dựng tối giản).</summary>
    public sealed class PlayerHandle
    {
        public int Index { get; }
        public PlayerLife Life { get; }
        public PlayerLauncher Launcher { get; }
        public Transform Transform => Life.transform;

        public PlayerHandle(int index, PlayerLife life, PlayerLauncher launcher)
        {
            Index = index;
            Life = life;
            Launcher = launcher;
        }
    }
}
