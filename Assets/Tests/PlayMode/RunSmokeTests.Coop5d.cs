using System.Collections;
using NUnit.Framework;
using Poinpy.Coop;
using Poinpy.Core;
using Poinpy.Gameplay;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Poinpy.Tests.PlayMode
{
    /// <summary>5d: Hub (nút 2 người) → CoopGame: roster 2 người, dây, camera nhóm, vùng chạm riêng, tắt slow-mo; ra Hub trả lại trạng thái Solo.</summary>
    public partial class RunSmokeTests
    {
        [UnityTest, Timeout(300000)]
        public IEnumerator HubCoopButton_LoadsCoopGame_WithTwoPlayersRopeAndGroupCamera()
        {
            Time.captureFramerate = TutorialFlowPlayTests.BotFrameRate;
            try
            {
                if (Bootstrap.Instance == null) UnityEngine.SceneManagement.SceneManager.LoadScene(SceneId.Boot.ToString());
                else Assert.IsTrue(SceneLoader.Load(SceneId.Hub));
                yield return WaitForScene(SceneId.Hub.ToString());

                Button coop = null;
                foreach (var b in Resources.FindObjectsOfTypeAll<Button>())
                    if (b.name == "CoopButton" && b.gameObject.scene.IsValid()) coop = b;
                Assert.IsNotNull(coop, "Hub thiếu CoopButton.");
                Assert.IsTrue(coop.interactable, "Nút 2 người phải bật.");
                coop.onClick.Invoke();
                yield return WaitForScene(SceneId.CoopGame.ToString());
                yield return null;

                var boot = Object.FindObjectOfType<CoopGameBootstrap>();
                Assert.IsNotNull(boot);
                Assert.IsTrue(CoopLaunchIntent.Active);
                Assert.AreEqual(2, boot.Roster.Count);
                Assert.IsNotNull(boot.Rope);
                Assert.IsFalse(TimeScaleService.SlowMoAllowed, "co-op tắt slow-mo.");
                var p1 = boot.Roster.Players[0];
                var p2 = boot.Roster.Players[1];
                Assert.AreEqual(1, p2.Launcher.PlayerIndex);
                Assert.AreNotSame(p1.Launcher.PointerSource, p2.Launcher.PointerSource, "mỗi người một vùng chạm.");
                Assert.AreNotEqual(p1.Life.GetComponentInChildren<SpriteRenderer>().color, p2.Life.GetComponentInChildren<SpriteRenderer>().color,
                    "tint P1/P2 khác nhau.");
                Assert.IsNotNull(Object.FindObjectOfType<CoopZoneOverlay>());

                var cam = Camera.main;
                var balance = Bootstrap.Balance;
                boot.BotPlayer2 = true;
                var end = Time.time + 5f;
                while (Time.time < end) yield return null;
                Assert.GreaterOrEqual(cam.orthographicSize, Mathf.Min(balance.coopZoomMin, 5.99f), "zoom không nhỏ hơn coopZoomMin.");
                Assert.IsFalse(p1.Life.IsDead || p2.Life.IsDead, "hai người còn sống sau 5s.");
                AssertNoErrors();

                // Ra Hub: trả lại trạng thái Solo.
                Assert.IsTrue(SceneLoader.Load(SceneId.Hub));
                yield return WaitForScene(SceneId.Hub.ToString());
                Assert.IsTrue(TimeScaleService.SlowMoAllowed, "ra khỏi co-op: slow-mo bật lại.");
                Assert.IsFalse(CoopLaunchIntent.Active, "Hub xoá intent co-op.");
                AssertNoErrors();
            }
            finally
            {
                Time.captureFramerate = 0;
                TimeScaleService.SlowMoAllowed = true;
            }
        }
    }
}
