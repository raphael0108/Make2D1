using System.Collections;
using NUnit.Framework;
using Poinpy.Coop;
using Poinpy.Core;
using Poinpy.Gameplay;
using UnityEngine;
using UnityEngine.TestTools;

namespace Poinpy.Tests.PlayMode
{
    /// <summary>Vùng chạm: bot P2 bật → P1 phóng được cả khi nhấn ở NỬA PHẢI màn hình (vùng toàn màn hình). 5e: lỗi 0a – bật bot P2 thì P1 phải vẫn điều khiển được sau mỗi lần phóng/đáp (input đi qua đúng router chia vùng như thật).</summary>
    public partial class RunSmokeTests
    {
        private const int Coop5eLaunches = 6;

        [UnityTest, Timeout(300000)]
        public IEnumerator CoopGame_BotPlayer2On_Player1KeepsLaunchingAfterEachLanding()
        {
            Time.captureFramerate = TutorialFlowPlayTests.BotFrameRate;
            try
            {
                if (Bootstrap.Instance == null) UnityEngine.SceneManagement.SceneManager.LoadScene(SceneId.Boot.ToString());
                else Assert.IsTrue(SceneLoader.Load(SceneId.Hub));
                yield return WaitForScene(SceneId.Hub.ToString());
                CoopLaunchIntent.Begin(null);
                Poinpy.Run.RunLauncher.Begin(Bootstrap.Balance, 315184509); // ghim seed: run ngẫu nhiên có thể cho đội thua sớm hợp lệ → test chập chờn
                Assert.IsTrue(SceneLoader.Load(SceneId.CoopGame));
                yield return WaitForScene(SceneId.CoopGame.ToString());
                yield return null;

                                var boot = Object.FindObjectOfType<CoopGameBootstrap>();
                Assert.IsNotNull(boot);
                var p1 = boot.Roster.Players[0];
                var finger = new ScriptedPointerSource();
                boot.UseInputSource(finger);
                                boot.BotPlayer2 = true;

                var launched = 0;
                p1.Launcher.Launched += _ => launched++;
                var left = new Vector2(Screen.width * 0.75f, Screen.height * 0.4f);

                for (var i = 0; i < Coop5eLaunches; i++)
                {
                    // Cả hai cùng gục = đội thua hợp lệ (bảng Hồi sinh, timeScale 0) – không phải lỗi input; chỉ chấp nhận khi đã phóng ≥3 lần.
                    if (Object.FindObjectOfType<Poinpy.Run.GameFlowController>().State != Poinpy.Run.GameFlowState.Playing)
                    {
                        Assert.GreaterOrEqual(launched, 3, Diag(boot, i, "đội thua quá sớm"));
                        break;
                    }
                    var deadline = Time.realtimeSinceStartup + 25f;
                    while (Time.realtimeSinceStartup < deadline && !(p1.Launcher.CanLaunch && p1.Life.GetComponent<PlayerGroundSensor>().IsGrounded && !p1.Life.IsDead))
                        yield return null;
                    Assert.IsTrue(p1.Launcher.CanLaunch, Diag(boot, i, $"P1 không sẵn sàng phóng sau 25s (timeScale={Time.timeScale})"));

                    var before = launched;
                    var y0 = p1.Transform.position.y;
                    finger.Press(left);
                    yield return null;
                    finger.MoveTo(left + new Vector2(0f, -Screen.height * 0.3f)); // kéo xuống → phóng lên
                    for (var f = 0; f < 30; f++) { if (f == 20) Debug.Log($"[5e] hold i={i} aiming={p1.Launcher.IsAiming} ortho={Camera.main.orthographicSize} screen={Screen.width}x{Screen.height} timeScale={Time.timeScale}"); yield return null; } // ~0.5s ở 60 fps (captureFramerate)
                    finger.Release();
                    var wait = Time.realtimeSinceStartup + 3f;
                    while (Time.realtimeSinceStartup < wait && launched == before) yield return null;
                    if (launched == before && (p1.Life.IsDead || Object.FindObjectOfType<Poinpy.Run.GameFlowController>().State != Poinpy.Run.GameFlowState.Playing))
                    {
                        Assert.GreaterOrEqual(launched, 3, Diag(boot, i, "P1 gục/đội thua quá sớm"));
                        break;
                    }
                    Assert.AreEqual(before + 1, launched, Diag(boot, i, "P1 kéo-thả mà không phóng"));

                    var rise = Time.realtimeSinceStartup + 3f;
                    var maxY = y0;
                    while (Time.realtimeSinceStartup < rise) { maxY = Mathf.Max(maxY, p1.Transform.position.y); yield return null; }
                    Assert.Greater(maxY - y0, 0.4f, Diag(boot, i, "P1 phóng nhưng không bay lên (bị dây/ghim giữ?)"));
                }
                AssertNoErrors();
            }
            finally
            {
                Time.captureFramerate = 0;
                TimeScaleService.SlowMoAllowed = true;
            }
        }

        private static string Diag(CoopGameBootstrap boot, int index, string message)
        {
            var p1 = boot.Roster.Players[0];
            var p2 = boot.Roster.Players[1];
            return $"lần {index + 1}: {message}. P1 pos={p1.Transform.position} grounded={p1.Life.GetComponent<PlayerGroundSensor>().IsGrounded} dead={p1.Life.IsDead} " +
                   $"charges={p1.Launcher.Charges.Remaining} | P2 pos={p2.Transform.position} grounded={p2.Life.GetComponent<PlayerGroundSensor>().IsGrounded} " +
                   $"| rope tension={boot.Rope.Tension} reeling={boot.Rope.IsReeling} dist={boot.Rope.Distance:F2}";
        }
    }
}
