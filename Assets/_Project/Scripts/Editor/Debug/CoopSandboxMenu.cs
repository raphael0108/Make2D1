using System.IO;
using Poinpy.Coop;
using Poinpy.Core;
using Poinpy.Editor.Art;
using Poinpy.Editor.Build;
using Poinpy.Editor.Setup;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Poinpy.Editor.DebugTools
{
    /// <summary>
    /// Poinpy/Debug/Coop Sandbox (phiên 5c): tạo scene <c>Debug/CoopSandbox.unity</c> (GameContext + <see cref="CoopSandbox"/> dùng prefab Player Solo)
    /// rồi mở nó; bấm Play để chơi thử dây 2 người (P1 nửa trái, P2 nửa phải màn hình – xem chú thích trong <see cref="CoopSandbox"/>).
    /// Không nằm trong Build Settings.
    /// </summary>
    public static class CoopSandboxMenu
    {
        public const string ScenePath = "Assets/_Project/Scenes/Debug/CoopSandbox.unity";

        [MenuItem("Poinpy/Debug/Coop Sandbox", priority = 101)]
        private static void Menu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!File.Exists(GameplayPrefabBuilder.PlayerPrefab))
            {
                Debug.LogError("[CoopSandbox] Chưa có prefab Player – chạy Poinpy/Build/Gameplay Prefabs trước.");
                return;
            }
            Build();
            Debug.Log($"[CoopSandbox] Đã tạo {ScenePath}. Bấm Play: P1 = nửa trái màn hình, P2 = nửa phải (kéo-thả phóng, chạm nhanh = dậm); S/↓ dậm; B bot P2; R hồi về đầu.");
        }

        public static void Build()
        {
            AnimationGenerator.EnsureFolder(Path.GetDirectoryName(ScenePath));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var balance = AssetDatabase.LoadAssetAtPath<GameBalance>(GameBalance.AssetPath);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GameplayPrefabBuilder.PlayerPrefab);

            var contextGo = new GameObject("GameContext");
            var context = contextGo.AddComponent<GameContext>();
            EditorSerialized.Set(context, "balance", balance);
            var catalog = AssetDatabase.LoadAssetAtPath<Poinpy.Meta.SkinCatalog>(Poinpy.Meta.SkinCatalog.AssetPath);
            if (catalog != null) EditorSerialized.Set(context, "skinCatalog", catalog);

            ProjectSetupMenu.CreateCamera(new Color(0.55f, 0.8f, 0.95f), 9f);
            var sandbox = new GameObject("CoopSandbox").AddComponent<CoopSandbox>();
            EditorSerialized.Set(sandbox, "playerPrefab", prefab);

            EditorSceneManager.SaveScene(scene, ScenePath);
        }
    }
}
