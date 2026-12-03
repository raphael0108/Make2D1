using System.Collections.Generic;
using Cinemachine;
using Poinpy.Core;
using Poinpy.Editor.Art;
using Poinpy.Editor.Setup;
using Poinpy.Gameplay;
using Poinpy.Run;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Poinpy.Editor.Build
{
    /// <summary>
    /// Menu <c>Poinpy/Build/Game Scene</c>: dựng màn thử Khu Vườn cao ~60 units trong <c>Game.unity</c>
    /// (ghi đè scene Game cũ). Một tilemap "Ground" (đất + platform, toàn bộ một chiều – GDD §10 #35) và tilemap
    /// "Walls" cứng hai bên (#33). Item đặt theo itemClearance (#37). Sau khi build tự kiểm tra và log lỗi đỏ nếu sai.
    /// </summary>
    public static class GameSceneBuilder
    {
        private static readonly Color SkyColor = new Color(0.62f, 0.85f, 0.98f);

        private const int FloorLeft = -5;
        private const int FloorRight = 4;
        private const int PitLeft = 0;
        private const int PitRight = 1;
        private const int WallLeftX = -6;
        private const int WallRightX = 5;
        private const int WallBottomY = -3;
        private const int WallTopY = 65; // tới sát BoundsTop (66): tường liền suốt chiều cao màn
        private const int CheckpointRowY = 49;
        private const int TopRowY = 59;
        private const float CameraBoundsHalfWidth = 40f; // rộng dư: camera cố định X, confiner chỉ kẹp trục Y
        private const float BoundsBottom = -6f;
        private const float BoundsTop = 66f;
        private const float KillZoneY = -6f;
        private static readonly Vector3 PlayerStart = new Vector3(-3f, 0f, 0f);

        // Đoạn platform [xMin, xMax] (tính theo ô), xoay vòng theo hàng.
        // Hàng "cách xa": hai platform nhỏ ở hai mép + tấm đá chặn giữa → đường nảy tường là lối tự nhiên.
        private static readonly int[] BounceRowsY = { 19, 35 };
        private static readonly int[] BounceLeft = { -5, -4 };
        private static readonly int[] BounceRight = { 3, 4 };
        private const int BounceSlabXMin = -3;
        private const int BounceSlabXMax = 2;
        private const int BounceSlabOffsetY = 3;

        private static readonly int[][] Segments =
        {
            new[] { -5, -2 }, new[] { 1, 4 }, new[] { -2, 1 }, new[] { -5, -3 }, new[] { 2, 4 }, new[] { -1, 2 },
        };

        private struct PlatformRow
        {
            public int Y;
            public int XMin;
            public int XMax;
            public float CenterX => (XMin + XMax + 1) * 0.5f;
            public int Length => XMax - XMin + 1;
            public float TopY => Y + 1;
        }

        [MenuItem("Poinpy/Build/Game Scene", priority = 21)]
        private static void Menu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var path = SceneLoader.GetScenePath(SceneId.Game);
            if (!EditorUtility.DisplayDialog("Poinpy – Build Game Scene",
                    $"Sẽ ghi đè {path} bằng màn thử Khu Vườn.", "Ghi đè", "Huỷ"))
                return;

            Build();
            Debug.Log($"[Poinpy] Đã dựng {path}. Mở scene và bấm Play.");
        }

        public static void Build()
        {
            LayerSetup.Configure();
            if (!GameplayPrefabBuilder.AllExist()) GameplayPrefabBuilder.BuildAll();

            var balance = AssetDatabase.LoadAssetAtPath<GameBalance>(GameBalance.AssetPath)
                          ?? ProjectSetupMenu.CreateOrGetGameBalance();
            var roles = SpriteRoles.LoadPaths();
            AnimationGenerator.EnsureFolder(SceneLoader.ScenesFolder);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var contextGo = new GameObject("GameContext");
            EditorSerialized.Set(contextGo.AddComponent<GameContext>(), "balance", balance);

            var cam = ProjectSetupMenu.CreateCamera(SkyColor, CameraFraming.OrthoSize(balance.levelWidth, balance.cameraWidthMargin, 1080f / 1920f));
            cam.gameObject.AddComponent<CinemachineBrain>();

            var tilemaps = BuildLevel(out var rows, out var groundMap, out var wallMap);
            var player = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(GameplayPrefabBuilder.PlayerPrefab));
            player.transform.position = PlayerStart;

            var vcam = BuildVirtualCamera(player.transform, balance);
            BuildKillZone();
            PlaceCheckpoint();
            PlacePortal(roles);
            PlacePickupsAndEnemies(rows, groundMap, wallMap, balance.itemClearance);
            BuildParallax(roles);
            BuildSystems(player, vcam);
            GameUiBuilder.AddToActiveScene();

            var ok = ValidateTilemapColliders(tilemaps);
            ok &= ValidateGroundIsOneWay(groundMap);
            ok &= ValidateNoPlatformsObject();
            ok &= ValidateItemsClearOfGround(groundMap, wallMap);
            ok &= ValidatePlayerCollider(player);
            ok &= ValidateLevelWidth(balance);
            EditorSceneManager.SaveScene(scene, SceneLoader.GetScenePath(SceneId.Game));
            if (ok) Debug.Log("[GameSceneBuilder] Kiểm tra tự động: tất cả OK.");
            else Debug.LogError("[GameSceneBuilder] Scene đã lưu nhưng KIỂM TRA TỰ ĐỘNG THẤT BẠI – xem lỗi đỏ phía trên.");
        }

        /// <summary>
        /// TilemapCollider2D chỉ xử lý thay đổi ô ở lượt update kế tiếp; builder lưu scene ngay trong cùng lời gọi
        /// (nhất là batchmode) nên phải ép sinh shape + composite trước khi lưu, nếu không CompositeCollider2D
        /// được serialize với 0 path và giữ nguyên rỗng khi mở scene.
        /// </summary>
        private static void BakeColliders(Tilemap map)
        {
            var tileCollider = map.GetComponent<TilemapCollider2D>();
            tileCollider.ProcessTilemapChanges();
            map.GetComponent<CompositeCollider2D>().GenerateGeometry();
        }

        private static bool ValidateGroundIsOneWay(Tilemap ground)
        {
            var effector = ground.GetComponent<PlatformEffector2D>();
            var composite = ground.GetComponent<CompositeCollider2D>();
            if (effector != null && effector.useOneWay && composite != null && composite.usedByEffector
                && ground.gameObject.layer == LayerSetup.LayerOf(LayerSetup.Ground)) return true;
            Debug.LogError("[GameSceneBuilder] Tilemap 'Ground' phải ở layer Ground, có PlatformEffector2D (useOneWay) và CompositeCollider2D.usedByEffector.", ground);
            return false;
        }

        private static bool ValidateLevelWidth(GameBalance balance)
        {
            var width = WallRightX + 1 - WallLeftX;
            if (Mathf.Approximately(balance.levelWidth, width)) return true;
            Debug.LogError($"[GameSceneBuilder] GameBalance.levelWidth = {balance.levelWidth} nhưng màn chơi (2 tường) rộng {width} – sửa GameBalance.asset.");
            return false;
        }

        private static bool ValidateNoPlatformsObject()
        {
            foreach (var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name != "Platforms") continue;
                Debug.LogError("[GameSceneBuilder] Còn object 'Platforms' – đất và platform phải gộp vào tilemap 'Ground'.", t);
                return false;
            }
            return true;
        }

        /// <summary>Quả, coin, quái, checkpoint: collider không được chồng lên ô Ground/Wall; quả/coin phải là trigger tĩnh.</summary>
        private static bool ValidateItemsClearOfGround(Tilemap ground, Tilemap walls)
        {
            var ok = true;
            var count = 0;
            foreach (var col in Object.FindObjectsOfType<Collider2D>())
            {
                var go = col.gameObject;
                var isPickup = go.GetComponent<FruitPickup>() != null || go.GetComponent<CoinPickup>() != null;
                var isOther = go.GetComponent<PatrolEnemy>() != null || go.GetComponent<Checkpoint>() != null;
                if (!isPickup && !isOther) continue;
                count++;

                if (isPickup)
                {
                    var body = go.GetComponent<Rigidbody2D>();
                    if (!col.isTrigger || (body != null && body.bodyType == RigidbodyType2D.Dynamic))
                    {
                        ok = false;
                        Debug.LogError($"[GameSceneBuilder] {go.name} phải là trigger, không Rigidbody2D động.", go);
                    }
                }

                var rect = ColliderWorldRect(col);
                foreach (var map in new[] { ground, walls })
                {
                    var cell = FirstSolidCellIn(map, rect);
                    if (cell == null) continue;
                    ok = false;
                    Debug.LogError($"[GameSceneBuilder] {go.name} tại {go.transform.position} chồng lên ô {map.name} {cell.Value}.", go);
                }
            }
            if (ok) Debug.Log($"[GameSceneBuilder] {count} item/quái/checkpoint không chồng lên Ground/Walls.");
            return ok;
        }

        /// <summary>Collider player không trigger, đáy collider trùng đáy pixel đặc frame Idle (#38).</summary>
        private static bool ValidatePlayerCollider(GameObject player)
        {
            var col = player.GetComponent<CapsuleCollider2D>();
            var expected = GameplayPrefabBuilder.PlayerBodyRect();
            var feetY = player.transform.position.y + expected.yMin;
            if (col == null || col.isTrigger)
            {
                Debug.LogError("[GameSceneBuilder] Player phải có CapsuleCollider2D không trigger.", player);
                return false;
            }
            var rect = ColliderWorldRect(col);
            const float tolerance = 0.01f;
            if (Mathf.Abs(rect.yMin - feetY) > tolerance || Mathf.Abs(rect.center.x - (player.transform.position.x + expected.center.x)) > tolerance)
            {
                Debug.LogError($"[GameSceneBuilder] Collider player lệch chân: đáy {rect.yMin:0.###} (cần {feetY:0.###}), tâm x {rect.center.x:0.###}.", player);
                return false;
            }
            Debug.Log($"[GameSceneBuilder] Collider player: size {col.size}, offset {col.offset}, đáy khớp chân (y={feetY:0.###}).");
            return true;
        }

        /// <summary>Hình chữ nhật thế giới của collider tính từ offset/size (không phụ thuộc physics world lúc edit).</summary>
        private static Rect ColliderWorldRect(Collider2D col)
        {
            var t = col.transform;
            var scale = new Vector2(Mathf.Abs(t.lossyScale.x), Mathf.Abs(t.lossyScale.y));
            Vector2 size;
            switch (col)
            {
                case CircleCollider2D c: size = Vector2.one * (c.radius * 2f); scale = Vector2.one * Mathf.Max(scale.x, scale.y); break;
                case BoxCollider2D b: size = b.size; break;
                case CapsuleCollider2D cap: size = cap.size; break;
                default: return new Rect(col.bounds.min, col.bounds.size);
            }
            var center = (Vector2)t.TransformPoint(col.offset);
            var worldSize = Vector2.Scale(size, scale);
            return new Rect(center - worldSize * 0.5f, worldSize);
        }

        private static Vector3Int? FirstSolidCellIn(Tilemap map, Rect rect)
        {
            const float eps = 0.001f;
            for (var x = Mathf.FloorToInt(rect.xMin + eps); x <= Mathf.FloorToInt(rect.xMax - eps); x++)
            for (var y = Mathf.FloorToInt(rect.yMin + eps); y <= Mathf.FloorToInt(rect.yMax - eps); y++)
            {
                var cell = new Vector3Int(x, y, 0);
                if (map.HasTile(cell)) return cell;
            }
            return null;
        }

        private static int CountTiles(Tilemap map)
        {
            var count = 0;
            foreach (var pos in map.cellBounds.allPositionsWithin)
                if (map.HasTile(pos)) count++;
            return count;
        }

        /// <returns>false nếu có tilemap có ô nhưng CompositeCollider2D.shapeCount = 0 (đã log lỗi đỏ).</returns>
        private static bool ValidateTilemapColliders(IEnumerable<Tilemap> tilemaps)
        {
            var ok = true;
            foreach (var map in tilemaps)
            {
                var tileCollider = map.GetComponent<TilemapCollider2D>();
                var composite = map.GetComponent<CompositeCollider2D>();
                var tiles = CountTiles(map);
                if (composite == null || composite.shapeCount <= 0)
                {
                    ok = false;
                    Debug.LogError($"[GameSceneBuilder] Tilemap '{map.name}': {tiles} ô nhưng CompositeCollider2D.shapeCount = " +
                                   $"{(composite != null ? composite.shapeCount : -1)} (TilemapCollider2D.shapeCount = {tileCollider.shapeCount}). " +
                                   "Kiểm tra Tile.colliderType (phải Grid/Sprite) và physics shape của sprite.", map);
                }
                else
                {
                    Debug.Log($"[GameSceneBuilder] Tilemap '{map.name}': {tiles} ô, composite {composite.pathCount} path / {composite.shapeCount} shape, bounds {composite.bounds.size}.");
                }
            }
            return ok;
        }

        // ---------- Level ----------

        private static Tilemap[] BuildLevel(out List<PlatformRow> rows, out Tilemap groundMap, out Tilemap wallMap)
        {
            var gridGo = new GameObject("Grid");
            gridGo.AddComponent<Grid>().cellSize = Vector3.one;

            // Đất + platform chung một tilemap, toàn bộ là platform một chiều (#35). Tường tách riêng, cứng.
            groundMap = CreateTilemap(gridGo.transform, "Ground", LayerSetup.Ground, true);
            wallMap = CreateTilemap(gridGo.transform, "Walls", LayerSetup.Wall, false);
            var wallMaterial = GameplayPrefabBuilder.BuildWallMaterial();
            wallMap.GetComponent<TilemapCollider2D>().sharedMaterial = wallMaterial;
            wallMap.GetComponent<CompositeCollider2D>().sharedMaterial = wallMaterial;

            var top = Load(GameplayPrefabBuilder.TileGroundTop);
            var fill = Load(GameplayPrefabBuilder.TileGroundFill);
            var platform = Load(GameplayPrefabBuilder.TilePlatformTop);
            var wall = Load(GameplayPrefabBuilder.TileWall);

            // Sàn: mặt trên y=0, có vực x=PitLeft..PitRight.
            for (var x = FloorLeft; x <= FloorRight; x++)
            {
                if (x >= PitLeft && x <= PitRight) continue;
                groundMap.SetTile(new Vector3Int(x, -1, 0), top);
                groundMap.SetTile(new Vector3Int(x, -2, 0), fill);
                groundMap.SetTile(new Vector3Int(x, -3, 0), fill);
            }

            for (var y = WallBottomY; y <= WallTopY; y++)
            {
                wallMap.SetTile(new Vector3Int(WallLeftX, y, 0), wall);
                wallMap.SetTile(new Vector3Int(WallRightX, y, 0), wall);
            }

            rows = new List<PlatformRow>();
            var segIndex = 0;
            for (var y = 3; y <= 55; y += 4)
            {
                if (Mathf.Abs(y - CheckpointRowY) <= 2) continue;
                if (System.Array.IndexOf(BounceRowsY, y) >= 0)
                {
                    foreach (var side in new[] { BounceLeft, BounceRight })
                    {
                        rows.Add(new PlatformRow { Y = y, XMin = side[0], XMax = side[1] });
                        for (var x = side[0]; x <= side[1]; x++) groundMap.SetTile(new Vector3Int(x, y, 0), platform);
                    }
                    for (var x = BounceSlabXMin; x <= BounceSlabXMax; x++)
                        groundMap.SetTile(new Vector3Int(x, y + BounceSlabOffsetY, 0), fill);
                    continue;
                }

                var seg = Segments[segIndex++ % Segments.Length];
                rows.Add(new PlatformRow { Y = y, XMin = seg[0], XMax = seg[1] });
                for (var x = seg[0]; x <= seg[1]; x++) groundMap.SetTile(new Vector3Int(x, y, 0), platform);
            }

            for (var x = -4; x <= 3; x++) groundMap.SetTile(new Vector3Int(x, CheckpointRowY, 0), platform);
            for (var x = -5; x <= 4; x++) groundMap.SetTile(new Vector3Int(x, TopRowY, 0), platform);

            var maps = new[] { groundMap, wallMap };
            foreach (var map in maps)
            {
                map.CompressBounds();
                BakeColliders(map);
            }
            return maps;
        }

        private static TileBase Load(string path) => AssetDatabase.LoadAssetAtPath<TileBase>(path);

        private static Tilemap CreateTilemap(Transform parent, string name, string layerName, bool oneWay)
        {
            var go = new GameObject(name) { layer = LayerSetup.LayerOf(layerName) };
            go.transform.SetParent(parent, false);
            var map = go.AddComponent<Tilemap>();
            go.AddComponent<TilemapRenderer>().sortingOrder = 0;

            var tileCollider = go.AddComponent<TilemapCollider2D>();
            tileCollider.usedByComposite = true;
            var composite = go.AddComponent<CompositeCollider2D>(); // tự thêm Rigidbody2D
            go.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;
            composite.geometryType = CompositeCollider2D.GeometryType.Polygons;

            if (oneWay)
            {
                composite.usedByEffector = true;
                var effector = go.AddComponent<PlatformEffector2D>();
                effector.useOneWay = true;
                effector.useOneWayGrouping = true;
                effector.surfaceArc = 170f;
                effector.useSideFriction = false;
                effector.useSideBounce = false;
            }
            return map;
        }

        // ---------- Camera ----------

        private static CinemachineVirtualCamera BuildVirtualCamera(Transform target, GameBalance balance)
        {
            var go = new GameObject("VCam");
            go.transform.position = new Vector3(0f, 3f, -10f);
            var vcam = go.AddComponent<CinemachineVirtualCamera>();
            vcam.Follow = target;
            vcam.m_Lens.Orthographic = true;
            vcam.m_Lens.OrthographicSize = CameraFraming.OrthoSize(balance.levelWidth, balance.cameraWidthMargin, 1080f / 1920f);

            var framing = vcam.AddCinemachineComponent<CinemachineFramingTransposer>();
            framing.m_ScreenX = 0.5f;
            framing.m_ScreenY = 0.62f;
            framing.m_DeadZoneWidth = 0.2f;
            framing.m_DeadZoneHeight = 0.08f;
            framing.m_XDamping = 0.6f;
            framing.m_YDamping = 0.6f;

            var boundsGo = new GameObject("CameraBounds") { layer = LayerMask.NameToLayer("Ignore Raycast") };
            var poly = boundsGo.AddComponent<PolygonCollider2D>();
            poly.isTrigger = true;
            poly.points = new[]
            {
                new Vector2(-CameraBoundsHalfWidth, BoundsBottom), new Vector2(CameraBoundsHalfWidth, BoundsBottom),
                new Vector2(CameraBoundsHalfWidth, BoundsTop), new Vector2(-CameraBoundsHalfWidth, BoundsTop),
            };
            var confiner = go.AddComponent<CinemachineConfiner2D>();
            confiner.m_BoundingShape2D = poly;
            confiner.m_Damping = 0f;
            return vcam;
        }

        // ---------- Đối tượng ----------

        private static void BuildKillZone()
        {
            var go = new GameObject("KillZone") { layer = LayerSetup.LayerOf(LayerSetup.Hazard) };
            go.transform.position = new Vector3(0f, KillZoneY, 0f);
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(14f, 2f);
            go.AddComponent<KillZone>();
        }

        private static void PlaceCheckpoint()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GameplayPrefabBuilder.CheckpointPrefab);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.position = new Vector3(0f, CheckpointRowY + 1f, 0f);
        }

        private static void PlacePortal(IReadOnlyDictionary<string, string> roles)
        {
            var go = new GameObject("Portal_Garden (trang trí)");
            go.transform.position = new Vector3(0f, TopRowY + 1f, 0f);
            go.transform.localScale = Vector3.one * 0.8f;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = SpriteRoles.RequireAt(roles, "Portal_Garden_Idle");
            sr.sortingOrder = 4;
        }

        /// <summary>Vùng lòng màn (ô) được đặt item: trong hai tường, dưới hàng đỉnh.</summary>
        private static readonly RectInt PlayArea = new RectInt(WallLeftX + 1, 0, WallRightX - WallLeftX - 1, TopRowY);

        private static void PlacePickupsAndEnemies(List<PlatformRow> rows, Tilemap groundMap, Tilemap wallMap, int clearance)
        {
            var root = new GameObject("Pickups_Enemies").transform;
            var taken = new HashSet<Vector2Int>();
            bool IsSolid(Vector2Int c) => groundMap.HasTile((Vector3Int)c) || wallMap.HasTile((Vector3Int)c);

            // Quả/coin: ô trống gần vị trí mong muốn nhất, cách Ground/Wall ≥ clearance ô (#37).
            void SpawnItem(string prefab, Vector2 desired)
            {
                if (!CellClearance.TryFindNearest(IsSolid, taken.Contains, CellClearance.CellOf(desired), clearance,
                        PlayArea, 4, out var cell))
                {
                    Debug.LogWarning($"[GameSceneBuilder] Không tìm được ô trống cho {System.IO.Path.GetFileNameWithoutExtension(prefab)} gần {desired} – bỏ qua.");
                    return;
                }
                taken.Add(cell);
                Spawn(prefab, CellClearance.CellCenter(cell), root);
            }
            var fruitTypes = (FruitType[])System.Enum.GetValues(typeof(FruitType));
            var fruitIndex = 0;
            var coinCount = 0;
            var slimeCount = 0;
            var longRowIndex = 0;

            for (var i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                SpawnItem(GameplayPrefabBuilder.FruitPrefab(fruitTypes[fruitIndex++ % fruitTypes.Length]),
                    new Vector2(row.CenterX, row.TopY + 1.5f));

                // Quả thứ hai lơ lửng giữa hai tầng, lệch về phía tầng kế.
                if (i % 2 == 0 && i + 1 < rows.Count)
                    SpawnItem(GameplayPrefabBuilder.FruitPrefab(fruitTypes[fruitIndex++ % fruitTypes.Length]),
                        new Vector2(rows[i + 1].CenterX, row.TopY + 1.5f));

                if (i % 2 == 1 && coinCount < 6)
                {
                    SpawnItem(GameplayPrefabBuilder.FruitCoinPrefab,
                        new Vector2(Mathf.Clamp(row.CenterX + 1.2f, -4.5f, 4.5f), row.TopY + 1.5f));
                    coinCount++;
                }

                if (row.Length >= 4)
                {
                    if (longRowIndex % 2 == 1 && slimeCount < 3)
                    {
                        // Quái đứng trên mặt platform: ô thân (ngay trên mặt) phải trống.
                        var bodyCell = new Vector2Int(Mathf.FloorToInt(row.CenterX), (int)row.TopY);
                        if (IsSolid(bodyCell) || IsSolid(bodyCell + Vector2Int.left) || IsSolid(bodyCell + Vector2Int.right))
                        {
                            Debug.LogWarning($"[GameSceneBuilder] Bỏ Slime ở hàng y={row.Y}: thân chạm Ground.");
                        }
                        else
                        {
                            Spawn(GameplayPrefabBuilder.SlimePrefab, new Vector3(row.CenterX, row.TopY + 0.02f, 0f), root);
                            slimeCount++;
                        }
                    }
                    longRowIndex++;
                }
            }

            // Phần thưởng gần mặt đất để thử nhặt ngay.
            SpawnItem(GameplayPrefabBuilder.FruitCoinPrefab, new Vector2(-1.5f, 1.5f));
        }

        private static GameObject Spawn(string prefabPath, Vector3 position, Transform parent)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath), parent);
            go.transform.position = position;
            return go;
        }

        // ---------- Parallax ----------

        private static void BuildParallax(IReadOnlyDictionary<string, string> roles)
        {
            BuildParallaxLayer(roles, "BG_Far", "BG_Garden_Far", 0.8f, -100, 2f, new Color(1f, 1f, 1f, 0.55f), -10f, 22f, 6f);
            BuildParallaxLayer(roles, "BG_Near", "BG_Garden_Near", 0.4f, -50, 1.5f, new Color(1f, 1f, 1f, 0.8f), -10f, 46f, 7f);
        }

        private static void BuildParallaxLayer(IReadOnlyDictionary<string, string> roles, string name, string rolePrefix,
            float factor, int sortingOrder, float scale, Color tint, float yMin, float yMax, float step)
        {
            var root = new GameObject(name);
            EditorSerialized.SetFloat(root.AddComponent<ParallaxLayer>(), "factor", factor);

            var xs = new[] { -3.5f, 2.5f, -1f, 3.5f, -4f, 0.5f };
            var i = 0;
            for (var y = yMin; y <= yMax; y += step, i++)
            {
                var go = new GameObject($"{name}_{i}");
                go.transform.SetParent(root.transform, false);
                go.transform.position = new Vector3(xs[i % xs.Length], y, 0f);
                go.transform.localScale = Vector3.one * scale;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = SpriteRoles.RequireAt(roles, $"{rolePrefix}{i % 4 + 1}");
                sr.color = tint;
                sr.sortingOrder = sortingOrder;
            }
        }

        // ---------- Hệ thống ----------

        private static void BuildSystems(GameObject player, CinemachineVirtualCamera vcam)
        {
            var systems = new GameObject("Systems");

            var startPoint = new GameObject("StartPoint");
            startPoint.transform.SetParent(systems.transform, false);
            startPoint.transform.position = PlayerStart;

            var respawn = systems.AddComponent<RespawnService>();
            EditorSerialized.Set(respawn, "startPoint", startPoint.transform);

            var session = systems.AddComponent<StageSession>();
            EditorSerialized.Set(session, "player", player.transform);

            var rig = systems.AddComponent<GameCameraRig>();
            EditorSerialized.Set(rig, "vcam", vcam);
            EditorSerialized.Set(rig, "target", player.transform);
            EditorSerialized.SetFloat(rig, "levelCenterX", (WallLeftX + WallRightX + 1) * 0.5f);

        }
    }
}
