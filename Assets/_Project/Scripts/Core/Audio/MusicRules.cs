namespace Poinpy.Core
{
    /// <summary>Chọn nhạc nền theo scene / loại ải. Cùng bản nhạc → AudioManager không phát lại (nhạc không đứt khi chuyển ải).</summary>
    public static class MusicRules
    {
        public static MusicId ForScene(SceneId scene)
        {
            switch (scene)
            {
                case SceneId.Game:
                case SceneId.CoopGame: return MusicId.Gameplay;
                case SceneId.Hub:
                case SceneId.Tutorial:
                    return MusicId.Hub; // Tutorial dùng lại nhạc Hub (plan 7d)
                default: return MusicId.None;
            }
        }

        public static MusicId ForStage(StageType type) => type == StageType.Boss ? MusicId.Boss : MusicId.Gameplay;
    }
}
