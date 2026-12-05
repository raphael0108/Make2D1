using System.Linq;
using Cinemachine;
using Poinpy.Core;
using Poinpy.Editor.Art;
using Poinpy.Editor.Setup;
using Poinpy.Gameplay;
using Poinpy.Run;
using Poinpy.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.Editor.Build
{
    /// <summary>
    /// Menu <c>Poinpy/Build/Tutorial Scene</c>: dựng <c>Tutorial.unity</c> (PHASE4_PLAN §3.1). Chỉ gồm hệ thống: camera, player, KillZone,
    /// <see cref="StageBuilder"/>, <see cref="TutorialDirector"/>, HUD + chữ tutorial + màn chọn buff. KHÔNG có RunDirector/GameFlowController
    /// nên không thể cộng coin/thưởng. Intro Stage dựng lúc chạy từ <see cref="TutorialChunkLibrary"/>.
    /// </summary>
    public static class TutorialSceneBuilder
    {
        private static readonly string[] TutorialBuffAssets = { "Buff_ExtraLaunch", "Buff_LaunchHeight", "Buff_FruitMagnet" };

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
            LayerSetup.Configure();
            if (!GameplayPrefabBuilder.AllExist()) GameplayPrefabBuilder.BuildAll();
            var balance = AssetDatabase.LoadAssetAtPath<GameBalance>(GameBalance.AssetPath)
                          ?? ProjectSetupMenu.CreateOrGetGameBalance();
            if (AssetDatabase.LoadAssetAtPath<BiomeCatalog>(BiomeCatalog.AssetPath) == null)
            {
                Debug.LogError("[TutorialSceneBuilder] Thiếu BiomeCatalog: chạy Poinpy/Build/Run Data trước. Không ghi đè Tutorial.unity.");
                return;
            }

            AnimationGenerator.EnsureFolder(SceneLoader.ScenesFolder);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // NewScene(Single) dọn asset không còn tham chiếu → nạp lại sau khi tạo scene.
            balance = AssetDatabase.LoadAssetAtPath<GameBalance>(GameBalance.AssetPath);
            var catalog = AssetDatabase.LoadAssetAtPath<BiomeCatalog>(BiomeCatalog.AssetPath);

            var contextGo = new GameObject("GameContext");
            var gameContext = contextGo.AddComponent<GameContext>();
            EditorSerialized.Set(gameContext, "balance", balance);
            var skinCatalog = AssetDatabase.LoadAssetAtPath<Poinpy.Meta.SkinCatalog>(Poinpy.Meta.SkinCatalog.AssetPath);
            if (skinCatalog != null) EditorSerialized.Set(gameContext, "skinCatalog", skinCatalog);

            var cam = ProjectSetupMenu.CreateCamera(GameSceneBuilder.SkyColor,
                CameraFraming.OrthoSize(balance.levelWidth, balance.cameraWidthMargin, 1080f / 1920f));
            cam.gameObject.AddComponent<CinemachineBrain>();

            var player = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(GameplayPrefabBuilder.PlayerPrefab));
            player.transform.position = GameSceneBuilder.PlayerStart;

            var vcam = GameSceneBuilder.BuildVirtualCamera(player.transform, balance, out var confiner, out var bounds);
            var killZone = GameSceneBuilder.BuildKillZone();
            var systems = BuildSystems(player, cam, vcam, confiner, bounds, killZone, catalog, out var director, out var session, out var fall);

            var ui = GameUiBuilder.BuildTutorialBase(session);
            var tutorialHud = BuildTutorialHud(ui.Root);
            EditorSerialized.Set(director, "fader", ui.Fader);
            EditorSerialized.Set(director, "buffPanel", ui.BuffChoice);
            EditorSerialized.Set(director, "hud", ui.Hud);
            EditorSerialized.Set(director, "tutorialHud", tutorialHud);
            EditorSerialized.SetObjects(director, "buffs", TutorialBuffAssets
                .Select(n => AssetDatabase.LoadAssetAtPath<RoguelikeBuff>($"{RunDataBuilder.BuffsDir}/{n}.asset")).ToArray());
            EditorSerialized.Set(fall, "viewCamera", cam);
            // fader phải ở cuối thứ tự sibling để phủ cả chữ hướng dẫn
            ui.Fader.transform.SetAsLastSibling();
            EditorUtility.SetDirty(systems);

            var ok = ValidateReferences(director);
            EditorSceneManager.SaveScene(scene, SceneLoader.GetScenePath(SceneId.Tutorial));
            EditorBuildSettings.scenes = SceneLoader.BuildOrder
                .Select(id => new EditorBuildSettingsScene(SceneLoader.GetScenePath(id), true))
                .ToArray();
            if (!ok) Debug.LogError("[TutorialSceneBuilder] Scene đã lưu nhưng còn tham chiếu chưa gán – xem lỗi đỏ phía trên.");
        }

        private static GameObject BuildSystems(GameObject player, Camera cam, CinemachineVirtualCamera vcam, CinemachineConfiner2D confiner,
            PolygonCollider2D bounds, Transform killZone, BiomeCatalog catalog, out TutorialDirector director, out StageSession session,
            out FallDeathLine fall)
        {
            var systems = new GameObject("Systems");
            var life = player.GetComponent<PlayerLife>();

            var startPoint = new GameObject("StartPoint");
            startPoint.transform.SetParent(systems.transform, false);
            startPoint.transform.position = GameSceneBuilder.PlayerStart;
            var respawn = systems.AddComponent<RespawnService>();
            EditorSerialized.Set(respawn, "startPoint", startPoint.transform);

            session = systems.AddComponent<StageSession>();
            EditorSerialized.Set(session, "player", player.transform);

            var rig = systems.AddComponent<GameCameraRig>();
            EditorSerialized.Set(rig, "vcam", vcam);
            EditorSerialized.Set(rig, "target", player.transform);
            EditorSerialized.SetFloat(rig, "levelCenterX", 0f); // giữa hai tường (−6 và 5, như GameSceneBuilder)

            var stageGo = new GameObject("StageBuilder");
            var builder = stageGo.AddComponent<StageBuilder>();
            builder.Configure(GameplayPrefabBuilder.LoadStagePrefabs(),
                AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(GameplayPrefabBuilder.WallMaterial));
            EditorUtility.SetDirty(builder);

            director = systems.AddComponent<TutorialDirector>();
            EditorSerialized.Set(director, "builder", builder);
            EditorSerialized.Set(director, "catalog", catalog);
            EditorSerialized.Set(director, "life", life);
            EditorSerialized.Set(director, "launcher", player.GetComponent<PlayerLauncher>());
            EditorSerialized.Set(director, "respawn", respawn);
            EditorSerialized.Set(director, "session", session);
            EditorSerialized.Set(director, "cameraRig", rig);
            EditorSerialized.Set(director, "confiner", confiner);
            EditorSerialized.Set(director, "cameraBounds", bounds);
            EditorSerialized.Set(director, "killZone", killZone);

            fall = systems.AddComponent<FallDeathLine>();
            EditorSerialized.Set(fall, "life", life);
            // director của FallDeathLine là RunDirector – để trống (chỉ dùng để chặn chết lúc chuyển ải).
            return systems;
        }

        /// <summary>Panel chữ tối thiểu: tiêu đề + 1–2 dòng, nhắc ngắn, nút xác nhận giữa màn, nút Bỏ qua góc phải.</summary>
        private static TutorialHud BuildTutorialHud(Transform parent)
        {
            var root = UiFactory.Rect(parent, "TutorialHud");
            UiFactory.Stretch(root);
            root.gameObject.AddComponent<Poinpy.UI.SafeAreaFitter>();
            var hud = root.gameObject.AddComponent<TutorialHud>();

            var plate = UiFactory.Panel(root, "InstructionPlate", new Color(0.08f, 0.05f, 0.18f, 0.88f), true);
            plate.raycastTarget = false;
            UiFactory.Place(plate.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -250f), new Vector2(940f, 270f));

            var title = UiFactory.Text(plate.transform, "Title", null, 58, new Color(1f, 0.85f, 0.3f));
            UiFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(880f, 80f));
            title.gameObject.AddComponent<LocalizedText>();
            title.enableAutoSizing = true;
            title.fontSizeMax = 58;
            title.fontSizeMin = 36;

            var body = UiFactory.Text(plate.transform, "Body", null, 42, Color.white, TextAlignmentOptions.Top);
            UiFactory.Place(body.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(880f, 150f));
            body.gameObject.AddComponent<LocalizedText>();
            body.enableWordWrapping = true;
            body.enableAutoSizing = true;
            body.fontSizeMax = 42;
            body.fontSizeMin = 28;

            var hint = UiFactory.Text(root, "Hint", null, 46, new Color(1f, 0.55f, 0.45f));
            UiFactory.Place(hint.rectTransform, new Vector2(0.5f, 0.3f), Vector2.zero, new Vector2(900f, 140f));
            hint.gameObject.AddComponent<LocalizedText>();
            hint.enableWordWrapping = true;

            var confirm = UiFactory.Button(root, "ConfirmButton", null, UiFactory.Orange, new Vector2(560f, 150f));
            UiFactory.Place((RectTransform)confirm.transform, new Vector2(0.5f, 0.4f), Vector2.zero, new Vector2(560f, 150f));
            var confirmLabel = confirm.GetComponentInChildren<TMP_Text>();
            var confirmText = confirmLabel.gameObject.GetComponent<LocalizedText>() ?? confirmLabel.gameObject.AddComponent<LocalizedText>();

            var skip = UiFactory.Button(root, "SkipButton", "tut.skip", UiFactory.Purple, new Vector2(240f, 90f));
            UiFactory.Place((RectTransform)skip.transform, new Vector2(1f, 1f), new Vector2(-30f, -170f), new Vector2(240f, 90f));
            ((RectTransform)skip.transform).pivot = new Vector2(1f, 1f);

            var so = new SerializedObject(hud);
            so.FindProperty("titleText").objectReferenceValue = title.GetComponent<LocalizedText>();
            so.FindProperty("bodyText").objectReferenceValue = body.GetComponent<LocalizedText>();
            so.FindProperty("hintText").objectReferenceValue = hint.GetComponent<LocalizedText>();
            so.FindProperty("confirmButton").objectReferenceValue = confirm;
            so.FindProperty("confirmLabel").objectReferenceValue = confirmText;
            so.FindProperty("skipButton").objectReferenceValue = skip;
            so.ApplyModifiedPropertiesWithoutUndo();
            confirm.gameObject.SetActive(false);
            return hud;
        }

        private static bool ValidateReferences(Object behaviour)
        {
            var ok = true;
            var prop = new SerializedObject(behaviour).GetIterator();
            for (var enter = true; prop.NextVisible(enter); enter = false)
            {
                if (prop.propertyType != SerializedPropertyType.ObjectReference || prop.name == "m_Script") continue;
                if (prop.objectReferenceValue != null) continue;
                Debug.LogError($"[TutorialSceneBuilder] {behaviour.GetType().Name}.{prop.name} chưa được gán.", behaviour);
                ok = false;
            }
            var buffs = new SerializedObject(behaviour).FindProperty("buffs");
            for (var i = 0; i < buffs.arraySize; i++)
            {
                if (buffs.GetArrayElementAtIndex(i).objectReferenceValue != null) continue;
                Debug.LogError($"[TutorialSceneBuilder] TutorialDirector.buffs[{i}] chưa gán (chạy Poinpy/Build/Run Data).", behaviour);
                ok = false;
            }
            return ok;
        }
    }
}
