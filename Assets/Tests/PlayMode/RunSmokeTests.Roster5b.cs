using System.Collections;
using System.Globalization;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Gameplay;
using Poinpy.Run;
using UnityEngine;
using UnityEngine.TestTools;

namespace Poinpy.Tests.PlayMode
{
    /// <summary>
    /// 5b: refactor seam đa người chơi không được đổi hành vi Solo. Chạy một run Solo seed cố định bằng bot phóng theo
    /// vector cố định (điều khiển trong FixedUpdate → không phụ thuộc fps), rồi so chữ ký kết quả với mốc chụp TRƯỚC refactor.
    /// </summary>
    public partial class RunSmokeTests
    {
        private const int RosterSeed = 12345;
        private const int RosterLaunches = 8;
        // Mốc chụp trước refactor 5b (xem CHANGELOG). Đổi gameplay Solo có chủ đích → chụp lại bằng cách đọc dòng "[RosterSignature]" trong log.
        private const string RosterGolden = "launches=6;dead=True;score=86;coins=1;x=-3;y=21;state=GameOver;won=False;runScore=86;coinsGained=1";

        [UnityTest, Timeout(600000)]
        public IEnumerator SoloRun_FixedSeed_BotSignatureUnchangedBySeamRefactor()
        {
            if (Bootstrap.Instance == null) UnityEngine.SceneManagement.SceneManager.LoadScene(SceneId.Boot.ToString());
            else Assert.IsTrue(SceneLoader.Load(SceneId.Hub));
            yield return WaitForScene(SceneId.Hub.ToString());
            RunLauncher.Begin(Bootstrap.Balance, debugSeed: RosterSeed, biomeIndex: 0);
            Assert.IsTrue(SceneLoader.Load(SceneId.Game));
            yield return EnterGameFromHubWithPending();
            var director = Director;
            var launcher = Object.FindObjectOfType<PlayerLauncher>();
            var life = Object.FindObjectOfType<PlayerLife>();
            var sensor = life.GetComponent<PlayerGroundSensor>();
            var session = Object.FindObjectOfType<StageSession>();
            var save = SaveSystem.Instance;
            var coinsBefore = save != null ? save.Data.coins : 0;

            var pattern = new[] { new Vector2(0.4f, 3.0f), new Vector2(-0.5f, 3.2f), new Vector2(0.3f, 2.6f), new Vector2(-0.2f, 3.4f) };
            // Bot chạy như một máy trạng thái trong FixedUpdate (không phụ thuộc fps, không treo khi game đóng băng lúc chết).
            var driver = new GameObject("RosterBotDriver").AddComponent<RosterBotDriver>();
            var launches = 0;
            var phase = 0; // 0 chờ đáp, 1 đứng yên, 2 phóng, 3 bay
            var counter = 0;
            var launchIndex = 0;
            var settleUntil = Time.time + 6f;
            driver.OnStep = () =>
            {
                if (launchIndex >= RosterLaunches || life.IsDead) { driver.Done = true; return; }
                switch (phase)
                {
                    case 0:
                        if (sensor.IsGrounded || Time.time >= settleUntil) { phase = 1; counter = 0; }
                        break;
                    case 1:
                        if (++counter >= 11) phase = 2; // 10 bước đứng yên + 1 bước chờ như bản chụp mốc
                        break;
                    case 2:
                        if (launcher.TryLaunch(pattern[launchIndex % pattern.Length])) launches++;
                        launchIndex++;
                        phase = 3;
                        counter = 0;
                        break;
                    default:
                        if (++counter >= 20) { phase = 0; settleUntil = Time.time + 6f; }
                        break;
                }
            };
            var realUntil = Time.realtimeSinceStartup + 120f;
            while (!driver.Done && !life.IsDead && Time.realtimeSinceStartup < realUntil) yield return null;
            Assert.IsTrue(driver.Done || life.IsDead, "Bot phóng không kết thúc trong 120s thời gian thật.");
            Object.Destroy(driver.gameObject);
            var landEnd = Time.realtimeSinceStartup + 20f; // chờ đáp để vị trí cuối ổn định (chết thì bỏ qua)
            while (!sensor.IsGrounded && !life.IsDead && Time.realtimeSinceStartup < landEnd) yield return null;

            var pos = life.transform.position;
            var sig = string.Format(CultureInfo.InvariantCulture, "launches={0};dead={1};score={2:0.###};coins={3};x={4:0};y={5:0}",
                launches, life.IsDead, session.Score.Total, session.Coins, pos.x, pos.y);

            var flow = Object.FindObjectOfType<GameFlowController>();
            if (life.IsDead)
            {
                // Chết: bảng hồi sinh (lượt quảng cáo có sẵn, nhưng bot không bấm) → hết đếm ngược = Game Over, chốt coin #22.
                var until = Time.realtimeSinceStartup + Bootstrap.Balance.reviveCountdownSeconds + 15f;
                while (flow.State != GameFlowState.GameOver && Time.realtimeSinceStartup < until) yield return null;
            }
            else
            {
                // Sống: kết thúc run bằng Portal ép (như ForcedPortals) → trạng thái cuối + coin vào save test.
                var stages = director.Run.StageCount;
                for (var i = 1; i <= stages; i++)
                {
                    GameEvents.RaisePortalReached();
                    if (i < stages)
                    {
                        yield return PickBuff();
                        var expected = i;
                        yield return WaitUntil(() => !director.Transitioning && director.Run.StageIndex == expected, $"chưa sang ải {expected}.");
                        yield return null;
                    }
                    else yield return WaitUntil(() => director.Run.Finished, "run chưa kết thúc sau Portal cuối.");
                }
            }
            yield return null;
            yield return null;
            sig += string.Format(CultureInfo.InvariantCulture, ";state={0};won={1};runScore={2};coinsGained={3}",
                flow.State, director.Run.Won, session.RunDisplayScore, (save != null ? save.Data.coins : 0) - coinsBefore);

            Debug.Log("[RosterSignature] " + sig);
            // Game Over đang đóng băng (timeScale 0): trả lại thời gian trước khi assert, kẻo assert fail làm runner treo ở TearDown.
            TimeScaleService.SetPaused(false);
            TimeScaleService.ClearSlowMo();
            Time.timeScale = 1f;
            Debug.Log("[RosterSignature] errors=" + errors.Count + (errors.Count > 0 ? " first=" + errors[0] : ""));
            AssertNoErrors();
            Assert.AreEqual(RosterGolden, sig, "Hành vi Solo của run seed cố định đã đổi so với trước refactor 5b.");
        }

        private sealed class RosterBotDriver : MonoBehaviour
        {
            public System.Action OnStep;
            public bool Done;

            private void FixedUpdate() => OnStep?.Invoke();
        }

        /// <summary>Vào Game từ Hub như EnterGameFromHub nhưng giữ RunRequest đã Begin sẵn (seed cố định).</summary>
        private IEnumerator EnterGameFromHubWithPending()
        {
            yield return WaitUntil(() => UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == SceneId.Game.ToString(), "chưa vào scene Game.");
            yield return WaitUntil(() => !SceneLoader.IsLoading, "SceneLoader vẫn báo đang load.");
            yield return null;
            Director = Object.FindObjectOfType<RunDirector>();
            Assert.IsNotNull(Director);
            var director = Director;
            yield return WaitUntil(() => director.Stage != null && !director.Transitioning, "ải đầu chưa sẵn sàng.");
        }
    }
}
