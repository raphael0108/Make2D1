using System.Linq;
using Poinpy.Core;
using Poinpy.Editor.Setup;
using Poinpy.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.Editor.Build
{
    /// <summary>
    /// Menu <c>Poinpy/Build/Tutorial Scene</c>: dựng <c>Tutorial.unity</c>. Phiên 4a = bản tạm (nút Hoàn thành/Bỏ qua);
    /// Phiên 4b thay bằng Intro Stage + TutorialDirector.
    /// </summary>
    public static class TutorialSceneBuilder
    {
        private static readonly Color Background = new Color(0.18f, 0.12f, 0.32f);

        [MenuItem("Poinpy/Build/Tutorial Scene", priority = 24)]
        private static void Menu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var path = SceneLoader.GetScenePath(SceneId.Tutorial);
            if (!EditorUtility.DisplayDialog("Poinpy – Build Tutorial Scene", $"Sẽ ghi đè {path}.", "Ghi đè", "Huỷ")) return;
            Build();
            Debug.Log($"[Poinpy] Đã dựng {path}.");
        }

        /// <summary>Batchmode: <c>-executeMethod Poinpy.Editor.Build.TutorialSceneBuilder.BuildBatch</c>.</summary>
        public static void BuildBatch() => Build();

        public static void Build()
        {
            var balance = AssetDatabase.LoadAssetAtPath<GameBalance>(GameBalance.AssetPath)
                          ?? ProjectSetupMenu.CreateOrGetGameBalance();
            Poinpy.Editor.Art.AnimationGenerator.EnsureFolder(SceneLoader.ScenesFolder);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ProjectSetupMenu.CreateCamera(Background, balance.cameraOrthoSize);
            UiFactory.EnsureEventSystem();
            var canvas = UiFactory.CreateCanvas("TutorialUI", 10);

            var title = UiFactory.Text(canvas.transform, "Title", "tut.placeholder", 64, Color.white);
            UiFactory.Place(title.rectTransform, new Vector2(0.5f, 0.6f), Vector2.zero, new Vector2(900f, 120f));
            var complete = UiFactory.Button(canvas.transform, "CompleteButton", "tut.placeholder_done", UiFactory.Orange, new Vector2(520f, 140f));
            UiFactory.Place((RectTransform)complete.transform, new Vector2(0.5f, 0.45f), Vector2.zero, new Vector2(520f, 140f));
            var skip = UiFactory.Button(canvas.transform, "SkipButton", "tut.skip", UiFactory.Purple, new Vector2(260f, 90f));
            UiFactory.Place((RectTransform)skip.transform, new Vector2(1f, 1f), new Vector2(-170f, -90f), new Vector2(260f, 90f));

            var host = new GameObject("TutorialPlaceholder").AddComponent<TutorialPlaceholder>();
            var so = new SerializedObject(host);
            so.FindProperty("completeButton").objectReferenceValue = complete;
            so.FindProperty("skipButton").objectReferenceValue = skip;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, SceneLoader.GetScenePath(SceneId.Tutorial));
            EditorBuildSettings.scenes = SceneLoader.BuildOrder
                .Select(id => new EditorBuildSettingsScene(SceneLoader.GetScenePath(id), true))
                .ToArray();
        }
    }
}
