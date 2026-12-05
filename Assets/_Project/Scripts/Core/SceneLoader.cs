using UnityEngine;
using UnityEngine.SceneManagement;

namespace Poinpy.Core
{
    /// <summary>Chuyển scene theo <see cref="SceneId"/>. Chỉ một lần load tại một thời điểm.</summary>
    public static class SceneLoader
    {
        /// <summary>Thứ tự scene trong Build Settings.</summary>
        public static readonly SceneId[] BuildOrder = { SceneId.Boot, SceneId.Hub, SceneId.Game, SceneId.Tutorial };

        public const string ScenesFolder = "Assets/_Project/Scenes";

        public static bool IsLoading { get; private set; }

        public static string GetSceneName(SceneId id) => id.ToString();

        public static string GetScenePath(SceneId id) => $"{ScenesFolder}/{GetSceneName(id)}.unity";

        /// <summary>Đường dẫn scene (Assets/…/Boot.unity) → <see cref="SceneId"/>; false nếu không phải scene của game.</summary>
        public static bool TryGetSceneId(string scenePath, out SceneId id)
        {
            id = SceneId.Boot;
            if (string.IsNullOrEmpty(scenePath)) return false;
            var normalized = scenePath.Replace('\\', '/');
            foreach (var candidate in BuildOrder)
            {
                if (string.Equals(normalized, GetScenePath(candidate), System.StringComparison.OrdinalIgnoreCase))
                {
                    id = candidate;
                    return true;
                }
            }
            return false;
        }

        public static bool Load(SceneId id)
        {
            if (IsLoading)
            {
                Debug.LogWarning($"[SceneLoader] Đang load scene khác, bỏ qua yêu cầu {id}.");
                return false;
            }

            IsLoading = true;
            GameEvents.RaiseSceneLoadStarted(id);

            var op = SceneManager.LoadSceneAsync(GetSceneName(id), LoadSceneMode.Single);
            if (op == null)
            {
                IsLoading = false;
                Debug.LogError($"[SceneLoader] Không load được scene {id} – đã có trong Build Settings chưa? (menu Poinpy/Setup/Build Scenes)");
                return false;
            }

            op.completed += _ =>
            {
                IsLoading = false;
                GameEvents.RaiseSceneLoaded(id);
            };
            return true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => IsLoading = false;
    }
}
