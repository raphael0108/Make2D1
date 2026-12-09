using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Poinpy.Coop;
using Poinpy.Core;
using Poinpy.Gameplay;
using UnityEngine;
using UnityEngine.TestTools;

namespace Poinpy.Tests.PlayMode
{
    /// <summary>
    /// 5c: sandbox dây Co-op (RopeLink/RopeRenderer/CoopSandbox). Mọi chờ đợi theo thời gian game (Time.time) với fps ghim
    /// (<c>POINPY_BOT_FPS</c>, mặc định 60) – không đếm frame; điều khiển bằng điều kiện trạng thái, có timeout kèm chẩn đoán.
    /// </summary>
    public class CoopRopeSandboxTests
    {
        private readonly List<string> errors = new List<string>();
        private GameObject contextGo;
        private GameObject sandboxGo;
        private CoopSandbox sandbox;

        [SetUp]
        public void SetUp()
        {
            errors.Clear();
            Time.captureFramerate = TutorialFlowPlayTests.BotFrameRate;
            LogAssert.ignoreFailingMessages = true;
            Application.logMessageReceived += OnLog;
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= OnLog;
            LogAssert.ignoreFailingMessages = false;
            Time.captureFramerate = 0;
            Time.timeScale = 1f;
            TimeScaleService.SlowMoAllowed = true; // static: không để rò sang fixture Solo
            TimeScaleService.ClearSlowMo();
            if (sandboxGo != null) Object.Destroy(sandboxGo);
            if (contextGo != null) Object.Destroy(contextGo);
        }

        private void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                errors.Add($"[{type}] {condition}\n{stackTrace}");
        }

        private void AssertNoErrors() => Assert.IsEmpty(errors, "Log lỗi trong lúc chạy:\n" + string.Join("\n---\n", errors));

        private IEnumerator Build()
        {
#if UNITY_EDITOR
            var balance = UnityEditor.AssetDatabase.LoadAssetAtPath<GameBalance>(GameBalance.AssetPath);
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Gameplay/Player_ClassicCat.prefab");
            Assert.IsNotNull(balance, "thiếu GameBalance.asset");
            Assert.IsNotNull(prefab, "thiếu prefab Player_ClassicCat");
            contextGo = new GameObject("TestGameContext");
            contextGo.SetActive(false);
            var ctx = contextGo.AddComponent<GameContext>();
            typeof(GameContext).GetField("balance", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(ctx, balance);
            contextGo.SetActive(true);

            sandboxGo = new GameObject("TestSandbox");
            sandboxGo.SetActive(false);
            sandbox = sandboxGo.AddComponent<CoopSandbox>();
            sandbox.PlayerPrefab = prefab;
            sandboxGo.SetActive(true);
#endif
            yield return null;
            Assert.IsNotNull(sandbox.Rope, "sandbox không dựng được dây");
        }

        private static IEnumerator WaitUntil(System.Func<bool> condition, float gameSeconds, System.Func<string> message)
        {
            var end = Time.time + gameSeconds;
            while (!condition())
            {
                if (Time.time > end) Assert.Fail($"Quá {gameSeconds}s thời gian game: {message()}");
                yield return null;
            }
        }

        private static IEnumerator Wait(float gameSeconds)
        {
            var end = Time.time + gameSeconds;
            while (Time.time < end) yield return null;
        }

        private PlayerGroundSensor Sensor(int i) => sandbox.Player(i).Life.GetComponent<PlayerGroundSensor>();
        private Vector2 Pos(int i) => sandbox.Player(i).Transform.position;

        private string Diag() =>
            $"P1={Pos(0)} g={Sensor(0).IsGrounded} | P2={Pos(1)} g={Sensor(1).IsGrounded} | rope {sandbox.Rope.Tension} d={sandbox.Rope.Distance:0.00} " +
            $"len={sandbox.Rope.CurrentLength:0.00} reel={sandbox.Rope.IsReeling} rescues={sandbox.Rescues.Rescues}";

        [UnityTest, Timeout(120000)]
        public IEnumerator Sandbox_BuildsTwoPlayersWithRope_SlackAtRest_NoErrors()
        {
            yield return Build();
            Assert.AreEqual(2, sandbox.Roster.Count);
            Assert.AreEqual(0, sandbox.Player(0).Launcher.PlayerIndex);
            Assert.AreEqual(1, sandbox.Player(1).Launcher.PlayerIndex);
            Assert.IsFalse(TimeScaleService.SlowMoAllowed, "co-op tắt slow-mo");
            yield return WaitUntil(() => Sensor(0).IsGrounded && Sensor(1).IsGrounded, 6f, Diag);
            yield return Wait(0.5f);
            Assert.AreEqual(RopeTension.Slack, sandbox.Rope.Tension, "hai người đứng gần nhau: dây chùng. " + Diag());
            Assert.Less(sandbox.Rope.Distance, sandbox.Rope.SlackLength);
            Assert.IsFalse(sandbox.Rope.IsReeling);
            var line = sandbox.Rope.GetComponent<LineRenderer>();
            Assert.IsTrue(line.enabled, "dây phải được vẽ");
            Assert.AreEqual(RopeRenderer.Segments + 1, line.positionCount);
            AssertNoErrors();
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator Hang_AnchorHolds_ThenAutoReelsUp_CountsOneRescue()
        {
            yield return Build();
            yield return WaitUntil(() => Sensor(0).IsGrounded && Sensor(1).IsGrounded, 6f, Diag);

            // P1 đứng ở mép sàn trái làm neo; P2 rơi vào hố ngay bên cạnh.
            sandbox.Player(0).Life.RespawnAt(new Vector3(-1.6f, 0.05f, 0f), 0f);
            yield return WaitUntil(() => Sensor(0).IsGrounded, 4f, Diag);
            var anchorStartX = Pos(0).x;
            sandbox.Player(1).Life.RespawnAt(new Vector3(0.8f, 0.5f, 0f), 0f);

            yield return WaitUntil(() => sandbox.Rope.IsHanging(1), 4f, Diag);
            Assert.IsTrue(sandbox.Rope.IsAnchor(0), "P1 đứng đất = neo. " + Diag());
            Assert.IsTrue(sandbox.Rope.IsHeld(1), "P2 được dây giữ, không chết vì rơi vực");

            var sawReel = false;
            var maxAnchorDrift = 0f;
            var deepest = 0f;
            var end = Time.time + 12f;
            while (!(Sensor(1).IsGrounded && sandbox.Rescues.Rescues > 0))
            {
                if (Time.time > end) Assert.Fail("P2 không được kéo lên và cứu trong 12s game. " + Diag());
                sawReel |= sandbox.Rope.IsReeling;
                maxAnchorDrift = Mathf.Max(maxAnchorDrift, Mathf.Abs(Pos(0).x - anchorStartX));
                deepest = Mathf.Min(deepest, Pos(1).y);
                Assert.IsFalse(sandbox.Player(1).Life.IsDead, "P2 không được chết/hồi lại khi đang treo");
                yield return null;
            }
            Assert.IsTrue(sawReel, "dây phải tự cuộn khi P2 treo");
            Assert.Less(maxAnchorDrift, 0.3f, "người neo không bị kéo tuột");
            Assert.Less(deepest, CoopSandbox.RescueFallY, "P2 phải xuống dưới vạch rơi (mới tính là cứu): y thấp nhất " + deepest);
            Assert.AreEqual(1, sandbox.Rescues.Rescues);
            Assert.IsTrue(Pos(1).y > -0.5f, "P2 phải đáp lên sàn, không kẹt dưới platform một chiều. " + Diag());
            AssertNoErrors();
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator Hang_PinnedAnchorCanStillLaunch_SwingingPartnerUp()
        {
            yield return Build();
            yield return WaitUntil(() => Sensor(0).IsGrounded && Sensor(1).IsGrounded, 6f, Diag);
            sandbox.Player(0).Life.RespawnAt(new Vector3(-1.6f, 0.05f, 0f), 0f);
            yield return WaitUntil(() => Sensor(0).IsGrounded, 4f, Diag);
            sandbox.Player(1).Life.RespawnAt(new Vector3(0.8f, 0.5f, 0f), 0f);
            yield return WaitUntil(() => sandbox.Rope.IsHanging(1), 4f, Diag);

            // Neo bị ghim vị trí khi bạn treo, nhưng phóng phải gỡ ghim và đi được ("quăng" bạn).
            var start = Pos(0);
            Assert.IsTrue(sandbox.Player(0).Launcher.TryLaunch(new Vector2(-1f, 1.5f)), "neo vẫn phóng được. " + Diag());
            var farthest = 0f;
            var end = Time.time + 0.6f;
            while (Time.time < end)
            {
                farthest = Mathf.Max(farthest, (Pos(0) - start).magnitude);
                yield return null;
            }
            // Bạn treo ở hết dây kéo ngược lại rất mạnh nên neo chỉ nhích được một đoạn ngắn rồi bị kéo về; nếu còn bị ghim thì dịch chuyển đúng 0.
            Assert.Greater(farthest, 0.1f, "neo phải rời chỗ sau khi phóng (không bị ghim). " + Diag());
            AssertNoErrors();
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator Throw_LaunchAwayFromGroundedPartner_DragsThemAlong_RopeNeverStretchesPastMax()
        {
            yield return Build();
            yield return WaitUntil(() => Sensor(0).IsGrounded && Sensor(1).IsGrounded, 6f, Diag);
            sandbox.Player(0).Life.RespawnAt(new Vector3(-7f, 0.05f, 0f), 0f);
            sandbox.Player(1).Life.RespawnAt(new Vector3(-4f, 0.05f, 0f), 0f);
            yield return WaitUntil(() => Sensor(0).IsGrounded && Sensor(1).IsGrounded, 4f, Diag);
            yield return Wait(0.3f);
            var partnerStart = Pos(1).x;

            // P1 phóng lên-trái (cách xa bạn): dây căng, bạn (đang là neo, nặng hơn) vẫn bị kéo theo.
            Assert.IsTrue(sandbox.Player(0).Launcher.TryLaunch(new Vector2(-1f, 1f)), "P1 phải phóng được");
            var maxDistance = 0f;
            var end = Time.time + 2f;
            while (Time.time < end)
            {
                maxDistance = Mathf.Max(maxDistance, sandbox.Rope.Distance);
                yield return null;
            }
            Assert.Greater(Mathf.Abs(Pos(1).x - partnerStart), 0.2f, "bạn phải bị kéo theo khi P1 phóng căng dây. " + Diag());
            Assert.LessOrEqual(maxDistance, sandbox.Rope.MaxLength + 0.35f, "dây không giãn quá tối đa nhiều. max=" + maxDistance);
            AssertNoErrors();
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator BothAirborne_NoAnchor_RopeKeepsThemClose_ThenFallenOnesRespawnNearEachOther()
        {
            yield return Build();
            yield return WaitUntil(() => Sensor(0).IsGrounded && Sensor(1).IsGrounded, 6f, Diag);
            // Cả hai trên không giữa hố, không ai đứng đất: không có neo, không "được giữ".
            sandbox.Player(0).Life.RespawnAt(new Vector3(0.5f, 3f, 0f), 0f);
            sandbox.Player(1).Life.RespawnAt(new Vector3(1.5f, 3f, 0f), 0f);
            yield return null;
            Assert.IsFalse(sandbox.Rope.IsHeld(0) || sandbox.Rope.IsHeld(1));
            var maxDistance = 0f;
            var end = Time.time + 8f;
            while (Time.time < end && !(Sensor(0).IsGrounded && Sensor(1).IsGrounded))
            {
                maxDistance = Mathf.Max(maxDistance, sandbox.Rope.Distance);
                yield return null;
            }
            Assert.IsTrue(Pos(0).y > CoopSandbox.KillY && Pos(1).y > CoopSandbox.KillY, "hồi lại sau khi rơi. " + Diag());
            Assert.IsTrue(Sensor(0).IsGrounded && Sensor(1).IsGrounded, "cả hai phải đáp được sau khi hồi. " + Diag());
            Assert.Less(maxDistance, sandbox.Rope.MaxLength + 0.35f, "dây giữ hai người không rời quá xa");
            AssertNoErrors();
        }
    }
}
