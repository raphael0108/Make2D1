using System.Collections.Generic;
using Poinpy.Core;
using Poinpy.Gameplay;
using UnityEngine;

namespace Poinpy.Coop
{
    /// <summary>
    /// Sandbox Co-op để chơi thử dây (phiên 5c, menu <c>Poinpy/Debug/Coop Sandbox</c>): 1 màn phẳng nhiều bục (đáy hố + bục một chiều + tường nảy),
    /// 2 player dùng prefab Solo nối bằng <see cref="RopeLink"/>. Input: màn hình chia đôi – nửa trái = P1, nửa phải = P2 (kéo-thả phóng như Solo,
    /// chạm nhanh = dậm; chuột chỉ có một con trỏ nên P1/P2 luân phiên, không đồng thời). Phím: S = P1 dậm, ↓ = P2 dậm, B = bật/tắt bot P2, R = hồi cả hai về chỗ đầu.
    /// Chỉ dùng để thử nghiệm; bố cục/hằng số ở đây là của sandbox, không phải số cân bằng gameplay (đó là <c>GameBalance.coop*</c>).
    /// </summary>
    public sealed class CoopSandbox : MonoBehaviour
    {
        // Bố cục sandbox (đơn vị world). Mặt trên sàn trái/phải = y 0; hố rộng 4u giữa x −1..3.
        public const float FloorTop = 0f;
        public const float PitLeft = -1f;
        public const float PitRight = 3f;
        /// <summary>Dưới mức này mà không được dây giữ → hồi cạnh bạn. Cao hơn mức này = vẫn "chưa rơi vực" của sandbox.</summary>
        public const float KillY = -9f;
        /// <summary>Dưới mức này (đáy sàn) mới tính là "xuống dưới vạch rơi của riêng mình" cho <see cref="RescueTracker"/> (Q7).</summary>
        public const float RescueFallY = -2f;
        private const float WallX = 10.5f;
        private const float PlatformThickness = 0.5f;
        private const int ZoneCount = 2;
        private const float BotSettleSeconds = 0.6f;

        public static readonly Vector2 Spawn1 = new Vector2(-6.5f, 0.05f);
        public static readonly Vector2 Spawn2 = new Vector2(-4.5f, 0.05f);

        [SerializeField] private GameObject playerPrefab;
        [SerializeField] private bool botPlayer2;

        private readonly RescueTracker rescues = new RescueTracker();
        private readonly List<GameObject> built = new List<GameObject>();
        private PlayerHandle[] players;
        private PlayerRoster roster;
        private RopeLink rope;
        private Camera cam;
        private Sprite square;
        private PointerZoneRouter router;
        private Vector2Int routerScreen;
        private float botStableSince = float.PositiveInfinity;

        public GameObject PlayerPrefab { get => playerPrefab; set => playerPrefab = value; }
        public PlayerRoster Roster => roster;
        public RopeLink Rope => rope;
        public RescueTracker Rescues => rescues;
        public bool BotPlayer2 { get => botPlayer2; set => botPlayer2 = value; }
        public PlayerHandle Player(int index) => players[index];

        private void Awake()
        {
            if (playerPrefab == null) { Debug.LogError("[CoopSandbox] Chưa gán playerPrefab.", this); return; }
            var balance = GameContext.Balance;
            if (balance == null) { Debug.LogError("[CoopSandbox] Thiếu GameBalance (GameContext).", this); return; }

            TimeScaleService.SlowMoAllowed = false; // Q3: co-op không slow-mo khi ngắm
            square = MakeSquareSprite();
            BuildLevel();
            SpawnPlayers();
            rope = RopeLink.Create(players[0], players[1], balance);
            RopeRenderer.Attach(rope);
            built.Add(rope.gameObject);
            SetupCamera();
            SetupInput();
        }

        private void OnDestroy()
        {
            TimeScaleService.SlowMoAllowed = true;
            TimeScaleService.ClearSlowMo();
            foreach (var go in built) if (go != null) Destroy(go);
            built.Clear();
        }

        // ---------- Dựng màn ----------

        private void BuildLevel()
        {
            var ground = LayerMask.NameToLayer("Ground");
            var wall = LayerMask.NameToLayer("Wall");
            if (ground < 0 || wall < 0) Debug.LogError("[CoopSandbox] Thiếu layer Ground/Wall – chạy Poinpy/Setup/Configure Layers.");
            var green = new Color(0.45f, 0.78f, 0.4f);

            OneWay("FloorLeft", new Vector2(-5f, FloorTop - PlatformThickness * 0.5f), new Vector2(8f, PlatformThickness), ground, green);
            OneWay("FloorRight", new Vector2(6f, FloorTop - PlatformThickness * 0.5f), new Vector2(6f, PlatformThickness), ground, green);
            // Cầu thang bục để leo (kiểm tra không kẹt platform một chiều khi dây kéo lên/xuống).
            Step("Step1", -6f, 3f);
            Step("Step2", -2f, 5.5f);
            Step("Step3", 2f, 8f);
            Step("Step4", 6f, 10.5f);

            var gray = new Color(0.5f, 0.5f, 0.6f);
            Solid("WallLeft", new Vector2(-WallX - 0.5f, 5f), new Vector2(1f, 40f), wall, gray);
            Solid("WallRight", new Vector2(WallX + 0.5f, 5f), new Vector2(1f, 40f), wall, gray);
        }

        private void Step(string name, float x, float topY) =>
            OneWay(name, new Vector2(x, topY - PlatformThickness * 0.5f), new Vector2(3f, PlatformThickness), LayerMask.NameToLayer("Ground"), new Color(0.45f, 0.78f, 0.4f));

        private void OneWay(string name, Vector2 center, Vector2 size, int layer, Color color)
        {
            var go = Block(name, center, size, layer, color);
            var col = go.GetComponent<BoxCollider2D>();
            col.usedByEffector = true;
            var eff = go.AddComponent<PlatformEffector2D>();
            eff.useOneWay = true;
            eff.surfaceArc = 180f;
        }

        private void Solid(string name, Vector2 center, Vector2 size, int layer, Color color) => Block(name, center, size, layer, color);

        private GameObject Block(string name, Vector2 center, Vector2 size, int layer, Color color)
        {
            var go = new GameObject(name) { layer = Mathf.Max(0, layer) };
            go.transform.SetParent(transform, false);
            go.transform.position = center;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = square;
            sr.color = color;
            sr.sortingOrder = 0;
            var col = go.AddComponent<BoxCollider2D>(); // sprite 1×1 → collider theo scale
            col.size = Vector2.one;
            var mat = new PhysicsMaterial2D("SandboxNoFriction") { friction = 0f, bounciness = 0f };
            col.sharedMaterial = mat;
            return go;
        }

        private static Sprite MakeSquareSprite()
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            tex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f);
        }

        // ---------- Người chơi ----------

        private void SpawnPlayers()
        {
            players = new PlayerHandle[ZoneCount];
            var spawns = new[] { Spawn1, Spawn2 };
            var tints = new[] { new Color(1f, 0.75f, 0.45f), new Color(0.55f, 0.8f, 1f) }; // P1 cam – P2 xanh (Q10)
            for (var i = 0; i < ZoneCount; i++)
            {
                var go = Instantiate(playerPrefab, spawns[i], Quaternion.identity);
                go.name = $"Player{i + 1}";
                built.Add(go);
                var launcher = go.GetComponent<PlayerLauncher>();
                launcher.PlayerIndex = i;
                var sr = go.GetComponentInChildren<SpriteRenderer>();
                if (sr != null) sr.color = tints[i];
                players[i] = new PlayerHandle(i, go.GetComponent<PlayerLife>(), launcher);
            }
            roster = new PlayerRoster(players);
        }

        private void SetupCamera()
        {
            cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("SandboxCamera") { tag = "MainCamera" };
                built.Add(go);
                cam = go.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.55f, 0.8f, 0.95f);
            }
            cam.orthographic = true;
            cam.orthographicSize = 9f;
            cam.transform.position = new Vector3(0f, 3f, -10f);
        }

        // ---------- Input: nửa trái P1, nửa phải P2 ----------

        private void SetupInput()
        {
            routerScreen = new Vector2Int(Screen.width, Screen.height);
            var w = routerScreen.x * 0.5f;
            var zones = new[] { new Rect(0f, 0f, w, routerScreen.y), new Rect(w, 0f, w, routerScreen.y) };
            router = new PointerZoneRouter(new LegacyPointerSource(), zones);
            AssignPointerSources();
        }

        private void AssignPointerSources()
        {
            players[0].Launcher.PointerSource = router.Source(0);
            players[1].Launcher.PointerSource = botPlayer2 ? (IPointerSource)new NullPointerSource() : router.Source(1);
        }

        private sealed class NullPointerSource : IPointerSource
        {
            public bool DivePressed => false;
            public int GetSamples(List<PointerSample> buffer) => 0;
        }

        private void Update()
        {
            if (players == null) return;
            if (Screen.width != routerScreen.x || Screen.height != routerScreen.y) SetupInput(); // Game view đổi cỡ
            if (Input.GetKeyDown(KeyCode.B)) { botPlayer2 = !botPlayer2; AssignPointerSources(); }
            if (Input.GetKeyDown(KeyCode.R)) ResetPlayers();
            if (Input.GetKeyDown(KeyCode.S)) players[0].Life.GetComponent<PlayerDive>().TryDive();
            if (Input.GetKeyDown(KeyCode.DownArrow)) players[1].Life.GetComponent<PlayerDive>().TryDive();
        }

        private void LateUpdate()
        {
            if (cam == null || players == null) return;
            var mid = (players[0].Transform.position.y + players[1].Transform.position.y) * 0.5f;
            var target = new Vector3(0f, Mathf.Max(3f, mid), cam.transform.position.z);
            cam.transform.position = Vector3.Lerp(cam.transform.position, target, 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime));
        }

        // ---------- Luật sandbox (mỗi tick vật lý) ----------

        private void FixedUpdate()
        {
            if (players == null || rope == null) return;
            for (var i = 0; i < ZoneCount; i++) TrackRescue(i);
            for (var i = 0; i < ZoneCount; i++) CheckFall(i);
            if (botPlayer2) StepBot();
        }

        private void TrackRescue(int i)
        {
            var p = players[i];
            var rb = p.Life.GetComponent<Rigidbody2D>();
            var sample = new RescueSample
            {
                Grounded = p.Life.GetComponent<PlayerGroundSensor>().IsGrounded,
                Hanging = rope.IsHanging(i),
                BelowFallLine = p.Transform.position.y < RescueFallY,
                OutOfLaunches = !p.Launcher.Charges.HasCharge,
                Falling = rb.velocity.y < 0f,
                Downed = p.Life.IsDead,
            };
            if (rescues.Update(i, sample)) Debug.Log($"[CoopSandbox] Cứu bạn! P{i + 1} được dây giữ lại – tổng {rescues.Rescues}.");
        }

        private void CheckFall(int i)
        {
            var p = players[i];
            if (p.Life.IsDead || p.Transform.position.y >= KillY || rope.IsHeld(i)) return;
            var other = players[1 - i];
            var pos = other.Life.IsDead || other.Transform.position.y < KillY
                ? (i == 0 ? Spawn1 : Spawn2)
                : (Vector2)other.Transform.position + Vector2.up;
            p.Life.RespawnAt(pos, 1f);
            rescues.ClearArmed();
        }

        /// <summary>Bot P2: đứng yên đủ lâu trên đất thì phóng về phía P1 (điều kiện theo thời gian vật lý, không theo frame).</summary>
        private void StepBot()
        {
            var bot = players[1];
            var grounded = bot.Life.GetComponent<PlayerGroundSensor>().IsGrounded;
            if (!grounded || bot.Life.IsDead) { botStableSince = float.PositiveInfinity; return; }
            if (float.IsPositiveInfinity(botStableSince)) botStableSince = Time.time;
            if (Time.time - botStableSince < BotSettleSeconds || !bot.Launcher.CanLaunch) return;

            var dx = Mathf.Sign(players[0].Transform.position.x - bot.Transform.position.x);
            bot.Launcher.TryLaunch(new Vector2(0.6f * dx, 2.5f));
            botStableSince = float.PositiveInfinity;
        }

        private void ResetPlayers()
        {
            players[0].Life.RespawnAt(Spawn1, 0.5f);
            players[1].Life.RespawnAt(Spawn2, 0.5f);
            rescues.ClearArmed();
        }

        // ---------- HUD debug ----------

        private void OnGUI()
        {
            if (rope == null) return;
            var s = Mathf.Max(1f, Screen.height / 540f);
            var style = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(14 * s), richText = true };
            GUI.Label(new Rect(8, 8, Screen.width - 16, 200 * s),
                $"<b>Coop Sandbox</b>  dây: {rope.Tension}  d={rope.Distance:0.00}/{rope.MaxLength:0.0}  len={rope.CurrentLength:0.00}" +
                $"  {(rope.IsReeling ? "<color=yellow>ĐANG CUỘN</color>" : "")}\n" +
                $"Neo: P1={rope.IsAnchor(0)} P2={rope.IsAnchor(1)}   Treo: P1={rope.IsHanging(0)} P2={rope.IsHanging(1)}   Cứu bạn: {rescues.Rescues}\n" +
                $"P1 (cam) = nửa TRÁI màn hình · P2 (xanh) = nửa PHẢI: kéo-thả để phóng, chạm nhanh = dậm. Phím: S/↓ dậm P1/P2 · B bot P2 ({(botPlayer2 ? "BẬT" : "tắt")}) · R hồi về đầu",
                style);
        }
    }
}
