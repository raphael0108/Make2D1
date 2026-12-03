using System.Linq;
using Poinpy.Core;
using Poinpy.Editor.Build;
using Poinpy.Run;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Poinpy.Editor.DebugTools
{
    /// <summary>
    /// <c>Poinpy/Debug/Preview Stage…</c>: chọn biome / ải / seed → sinh + dựng ải vào một scene tạm (cộng thêm, không lưu),
    /// chạy <see cref="StageLayoutValidator"/> và hiện chữ ký layout (cùng seed phải ra cùng chữ ký).
    /// </summary>
    public class StagePreviewWindow : EditorWindow
    {
        private const string PreviewSceneName = "StagePreview (tạm, không lưu)";

        private int biomeIndex;
        private StageType stageType = StageType.Hybrid;
        private int seed = 123;
        private string report = "";
        private bool lastOk = true;

        [MenuItem("Poinpy/Debug/Preview Stage…", priority = 30)]
        public static void Open() => GetWindow<StagePreviewWindow>("Stage Preview");

        private void OnGUI()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<BiomeCatalog>(BiomeCatalog.AssetPath);
            var pool = AssetDatabase.LoadAssetAtPath<ChunkPool>(ChunkPool.AssetPath);
            if (catalog == null || pool == null)
            {
                EditorGUILayout.HelpBox("Thiếu BiomeCatalog hoặc ChunkPool: chạy Poinpy/Build/Run Data và Poinpy/Build/Starter Chunks.", MessageType.Warning);
                return;
            }

            biomeIndex = EditorGUILayout.Popup("Biome", biomeIndex, catalog.biomes.Select(b => b.biomeId).ToArray());
            stageType = (StageType)EditorGUILayout.EnumPopup("Ải", stageType);
            seed = EditorGUILayout.IntField("Seed", seed);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Dựng ải")) Build(catalog, pool);
                if (GUILayout.Button("Seed ngẫu nhiên")) { seed = Random.Range(0, int.MaxValue); Build(catalog, pool); }
                if (GUILayout.Button("Đóng preview")) ClosePreview();
            }

            if (!string.IsNullOrEmpty(report))
                EditorGUILayout.HelpBox(report, lastOk ? MessageType.Info : MessageType.Error);
        }

        private void Build(BiomeCatalog catalog, ChunkPool pool)
        {
            var balance = AssetDatabase.LoadAssetAtPath<GameBalance>(GameBalance.AssetPath);
            var biome = catalog.biomes[biomeIndex];
            var rules = GenerationRules.FromBalance(balance, stageType);
            var layout = StageGenerator.Generate(pool.chunks, stageType, biomeIndex, rules, seed);
            var errors = StageLayoutValidator.Validate(layout, rules);

            ClosePreview();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            scene.name = PreviewSceneName;
            SceneManager.SetActiveScene(scene);

            var go = new GameObject("StageBuilder");
            var builder = go.AddComponent<StageBuilder>();
            builder.Configure(PreviewPrefabs(), AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(GameplayPrefabBuilder.WallMaterial));
            var result = builder.Build(layout, biome);

            lastOk = errors.Count == 0;
            report = $"{biome.biomeId} / {stageType} / seed {seed}\n" +
                     $"Chữ ký: {StageSignature.Of(layout)}\n" +
                     $"{layout.Placements.Count} chunk, cao {layout.TotalHeight}u, Portal cao {layout.PortalHeight:0}u, " +
                     $"{result.Checkpoints.Count} checkpoint, {layout.Spawns.Count} đối tượng, {layout.Ground.Count} ô Ground.\n" +
                     (lastOk ? "Validator: OK" : "Validator: " + errors.Count + " lỗi (xem Console)\n" + string.Join("\n", errors.Take(3)));
            foreach (var error in errors) Debug.LogError($"[StagePreview] {error}");

            Selection.activeGameObject = go;
            SceneView.lastActiveSceneView?.Frame(new Bounds(new Vector3(0f, result.WorldMaxY * 0.5f, 0f), new Vector3(14f, result.WorldMaxY, 1f)), true);
        }

        private static StagePrefabs PreviewPrefabs() => new StagePrefabs
        {
            fruits = new[]
            {
                Load("Fruit_Strawberry"), Load("Fruit_Grape"), Load("Fruit_Orange"), Load("Fruit_Watermelon"),
            },
            fruitCoin = AssetDatabase.LoadAssetAtPath<GameObject>(GameplayPrefabBuilder.FruitCoinPrefab),
            checkpoint = AssetDatabase.LoadAssetAtPath<GameObject>(GameplayPrefabBuilder.CheckpointPrefab),
        };

        private static GameObject Load(string name) =>
            AssetDatabase.LoadAssetAtPath<GameObject>($"{GameplayPrefabBuilder.PrefabDir}/{name}.prefab");

        private static void ClosePreview()
        {
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene.name != PreviewSceneName) continue;
                EditorSceneManager.CloseScene(scene, true);
                return;
            }
        }
    }
}
