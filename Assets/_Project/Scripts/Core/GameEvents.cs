using System;

namespace Poinpy.Core
{
    /// <summary>Event toàn cục giữa các hệ thống. Thêm event mới ở đây thay vì gọi chéo singleton.</summary>
    public static class GameEvents
    {
        public static event Action<SceneId> SceneLoadStarted;
        public static event Action<SceneId> SceneLoaded;

        internal static void RaiseSceneLoadStarted(SceneId id) => SceneLoadStarted?.Invoke(id);
        internal static void RaiseSceneLoaded(SceneId id) => SceneLoaded?.Invoke(id);
    }
}
