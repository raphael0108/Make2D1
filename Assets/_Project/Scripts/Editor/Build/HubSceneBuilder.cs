using Poinpy.Core;
using Poinpy.Editor.Art;
using Poinpy.Meta;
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
    /// Menu <c>Poinpy/Build/Hub Scene</c>: dựng <c>Hub.unity</c> (ghi đè): bệ + Poinpy đang mặc (đọc SkinCatalog), UI do
    /// <see cref="HubUiBuilder"/> (top bar, Home + khung buff, bottom bar 5 ô, 3 màn con rỗng, popup, Toast).
    /// </summary>
    public static class HubSceneBuilder
    {
        private static readonly Color SkyColor = new Color(0.45f, 0.75f, 0.95f);
        private static readonly Color PedestalColor = new Color(0.55f, 0.38f, 0.25f);
        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        [MenuItem("Poinpy/Build/Hub Scene", priority = 23)]
        private static void Menu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var path = SceneLoader.GetScenePath(SceneId.Hub);
            if (!EditorUtility.DisplayDialog("Poinpy – Build Hub Scene", $"Sẽ ghi đè {path}.", "Ghi đè", "Huỷ")) return;

            Build();
            Debug.Log($"[Poinpy] Đã dựng {path}. Mở scene và bấm Play (hoặc Poinpy/Play From Boot).");
        }

        public static void Build()
        {
            if (!GameplayPrefabBuilder.AllExist()) GameplayPrefabBuilder.BuildAll();

            var balance = AssetDatabase.LoadAssetAtPath<GameBalance>(GameBalance.AssetPath)
                          ?? ProjectSetupMenu.CreateOrGetGameBalance();
            var catalog = AssetDatabase.LoadAssetAtPath<SkinCatalog>(SkinCatalog.AssetPath);
            var theme = AssetDatabase.LoadAssetAtPath<RarityTheme>(RarityTheme.AssetPath);
            if (catalog == null || theme == null)
            {
                Debug.LogError("[HubSceneBuilder] Thiếu SkinCatalog/RarityTheme – chạy menu Poinpy/Build/Skin Data trước.");
                return;
            }
            var roles = SpriteRoles.LoadPaths();
            AnimationGenerator.EnsureFolder(SceneLoader.ScenesFolder);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ProjectSetupMenu.CreateCamera(SkyColor, balance.cameraOrthoSize);

            var previewRoot = BuildPreview(balance, catalog);
            UiFactory.EnsureEventSystem();
            var canvas = UiFactory.CreateCanvas("HubUI", 10);
            HubUiBuilder.Build(canvas.transform, roles, previewRoot, balance, catalog, theme);

            EditorSceneManager.SaveScene(scene, SceneLoader.GetScenePath(SceneId.Hub));
        }

        // ---------- Poinpy đang mặc ----------

        private static GameObject BuildPreview(GameBalance balance, SkinCatalog catalog)
        {
            var previewRoot = new GameObject("PreviewRoot");
            var pedestal = new GameObject("Pedestal");
            pedestal.transform.SetParent(previewRoot.transform, false);
            pedestal.transform.position = new Vector3(0f, -1.9f, 0f);
            pedestal.transform.localScale = new Vector3(4.5f, 0.9f, 1f);
            var pedestalRenderer = pedestal.AddComponent<SpriteRenderer>();
            pedestalRenderer.sprite = UiFactory.Rounded();
            pedestalRenderer.color = PedestalColor;
            pedestalRenderer.sortingOrder = 5;

            // Mặt trên bệ = tâm + nửa chiều cao sprite đã scale. Pivot sprite là Bottom Center nhưng đáy pixel đặc
            // cao hơn pivot một đoạn tuỳ skin (footOffset) nên HubSkinPreview hạ nhân vật xuống cho chân chạm bệ.
            var pedestalTopY = pedestal.transform.position.y
                               + pedestalRenderer.sprite.bounds.size.y * pedestal.transform.localScale.y * 0.5f;
            var root = new GameObject("Poinpy");
            root.transform.SetParent(previewRoot.transform, false);
            root.transform.position = new Vector3(0f, pedestalTopY, 0f);
            root.transform.localScale = Vector3.one * 3f;
            var sr = root.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 10;
            var animator = root.AddComponent<Animator>();

            var preview = root.AddComponent<HubSkinPreview>();
            EditorSerialized.Set(preview, "spriteRenderer", sr);
            EditorSerialized.Set(preview, "animator", animator);
            EditorSerialized.Set(preview, "catalog", catalog);
            EditorSerialized.SetFloat(preview, "standY", pedestalTopY);

            // Xem trước khi chưa Play: Idle của skin gốc.
            var def = catalog.Default(balance);
            if (def != null)
            {
                if (def.idleFrames != null && def.idleFrames.Length > 0) sr.sprite = def.idleFrames[0];
                root.transform.position = new Vector3(0f, pedestalTopY - def.footOffset * root.transform.localScale.y, 0f);
                animator.runtimeAnimatorController = def.overrideController;
            }
            return previewRoot;
        }
    }
}
