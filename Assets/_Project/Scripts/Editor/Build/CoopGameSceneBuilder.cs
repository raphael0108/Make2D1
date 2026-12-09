using Poinpy.Coop;
using Poinpy.Core;
using Poinpy.Gameplay;
using Poinpy.Run;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Poinpy.Editor.Build
{
    /// <summary>
    /// Menu <c>Poinpy/Build/Coop Game Scene</c> (5d): dựng <c>CoopGame.unity</c> bằng đúng builder Solo (<see cref="GameSceneBuilder"/>) rồi gắn
    /// <see cref="CoopGameBootstrap"/> (sinh P2 + dây + camera nhóm + vùng chạm lúc chạy). Cũng đưa CoopGame vào Build Settings.
    /// </summary>
    public static class CoopGameSceneBuilder
    {
        [MenuItem("Poinpy/Build/Coop Game Scene", priority = 22)]
        private static void Menu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var path = SceneLoader.GetScenePath(SceneId.CoopGame);
            if (!EditorUtility.DisplayDialog("Poinpy – Build Coop Game Scene", $"Sẽ ghi đè {path}.", "Ghi đè", "Huỷ")) return;
            Build();
            Debug.Log($"[Poinpy] Đã dựng {path} và cập nhật Build Settings.");
        }

        public static void Build()
        {
            GameSceneBuilder.Build(SceneId.CoopGame, AddBootstrap);
            EditorBuildSettings.scenes = System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(SceneLoader.BuildOrder,
                id => new EditorBuildSettingsScene(SceneLoader.GetScenePath(id), true)));
            AssetDatabase.SaveAssets();
        }

        private static void AddBootstrap()
        {
            var player = Object.FindObjectOfType<PlayerLife>();
            var go = new GameObject("CoopGame");
            var bootstrap = go.AddComponent<CoopGameBootstrap>();
            EditorSerialized.Set(bootstrap, "playerPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(GameplayPrefabBuilder.PlayerPrefab));
            EditorSerialized.Set(bootstrap, "player1", player);
            EditorSerialized.Set(bootstrap, "director", Object.FindObjectOfType<RunDirector>());
            EditorSerialized.Set(bootstrap, "flow", Object.FindObjectOfType<GameFlowController>());
            EditorSerialized.Set(bootstrap, "clock", Object.FindObjectOfType<SpeedRushClock>());
            EditorSerialized.Set(bootstrap, "fallLine", Object.FindObjectOfType<FallDeathLine>());
            EditorSerialized.Set(bootstrap, "session", Object.FindObjectOfType<StageSession>());
            EditorSerialized.Set(bootstrap, "cameraRig", Object.FindObjectOfType<GameCameraRig>());
            EditorSerialized.Set(bootstrap, "viewCamera", Camera.main);
        }
    }
}
