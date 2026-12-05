using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Gameplay;
using Poinpy.Run;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Poinpy.Tests.PlayMode
{
    /// <summary>
    /// FTUE chơi thật (Phiên 4b): bot dùng <see cref="ScriptedPointerSource"/> đi từ Boot qua 13 bước của Intro Stage tới Hub;
    /// chết ở một bước thì đặt lại đúng bước, không có bảng hồi sinh / Game Over, không đụng coin.
    /// </summary>
    public class TutorialFlowPlayTests
    {
        private const int MaxWaitFrames = 1800;
        private const float MinWaitSeconds = 8f;
        private const float BotTimeoutSeconds = 300f;

        private readonly List<string> errors = new List<string>();
        private string saveDir;

        [SetUp]
        public void SetUp()
        {
            errors.Clear();
            LogAssert.ignoreFailingMessages = true;
            Application.logMessageReceived += OnLog;
#if UNITY_EDITOR
            UnityEditor.SessionState.EraseString(Bootstrap.EditorReturnSceneKey);
#endif
            FtueRouter.TestOverride = null;
            TutorialLauncher.Clear();
            TutorialDirector.AspectOverride = 1080f / 1920f;
            saveDir = Path.Combine(Path.GetTempPath(), "PoinpyTutorialTest_" + System.Guid.NewGuid().ToString("N"));
            SavePaths.DirectoryOverride = saveDir;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Application.logMessageReceived -= OnLog;
            LogAssert.ignoreFailingMessages = false;
            TutorialDirector.AspectOverride = null;
            Time.timeScale = 1f;
            HubLaunchIntent.Clear();

            yield return WaitUntil(() => !SceneLoader.IsLoading, "SceneLoader kẹt ở trạng thái đang load.");
            if (Bootstrap.Instance != null) Object.Destroy(Bootstrap.Instance.gameObject);
            yield return WaitUntil(() => Bootstrap.Instance == null, "Bootstrap tạm chưa bị huỷ.");
            SavePaths.DirectoryOverride = null;
            FtueRouter.TestOverride = SceneId.Hub;
            SceneManager.LoadScene(SceneId.Boot.ToString());
            yield return WaitUntil(
                () => Bootstrap.Instance != null && SceneManager.GetActiveScene().name == SceneId.Hub.ToString() && !SceneLoader.IsLoading,
                "Không dựng lại được Bootstrap + Hub sau test.");
            FtueRouter.TestOverride = null;
            try { if (Directory.Exists(saveDir)) Directory.Delete(saveDir, true); } catch (IOException) { }
        }

        private void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                errors.Add($"[{type}] {condition}\n{stackTrace}");
        }

        private void AssertNoErrors() => Assert.IsEmpty(errors, "Log lỗi trong lúc chạy:\n" + string.Join("\n---\n", errors));

        private static IEnumerator WaitUntil(System.Func<bool> condition, string message) => WaitUntil(condition, () => message);

        private static IEnumerator WaitUntil(System.Func<bool> condition, System.Func<string> message)
        {
            // Fail chỉ khi vượt CẢ số frame lẫn thời gian thật (batch chạy hàng nghìn frame/giây nên số frame một mình là quá ngắn).
            var start = Time.realtimeSinceStartup;
            for (var i = 0; ; i++)
            {
                if (condition()) yield break;
                if (i >= MaxWaitFrames && Time.realtimeSinceStartup - start >= MinWaitSeconds) break;
                yield return null;
            }
            Assert.Fail(message());
        }

        private static IEnumerator Reboot()
        {
            yield return WaitUntil(() => !SceneLoader.IsLoading, "SceneLoader kẹt ở trạng thái đang load.");
            if (Bootstrap.Instance != null) Object.Destroy(Bootstrap.Instance.gameObject);
            yield return WaitUntil(() => Bootstrap.Instance == null, "Bootstrap cũ chưa bị huỷ.");
            SceneManager.LoadScene(SceneId.Boot.ToString());
        }

        private static IEnumerator WaitForScene(SceneId id)
        {
            yield return WaitUntil(() => SceneManager.GetActiveScene().name == id.ToString() && !SceneLoader.IsLoading,
                $"Không vào được scene {id} (đang ở {SceneManager.GetActiveScene().name}).");
            yield return null;
        }

        private string SaveText() => File.ReadAllText(Path.Combine(saveDir, SaveStore.FileName)).Replace(" ", "");

        /// <summary>Boot save trống → Tutorial, chờ Intro Stage dựng xong.</summary>
        private IEnumerator EnterTutorial()
        {
            yield return Reboot();
            yield return WaitForScene(SceneId.Tutorial);
            var director = Object.FindObjectOfType<TutorialDirector>();
            Assert.IsNotNull(director, "Tutorial không có TutorialDirector.");
            yield return WaitUntil(() => director.Ready, "Intro Stage chưa sẵn sàng.");
        }

        [UnityTest]
        public IEnumerator Ftue_FullRun_ByBot()
        {
            yield return EnterTutorial();
            var director = Object.FindObjectOfType<TutorialDirector>();
            Assert.AreEqual(TutorialMode.Ftue, director.Mode);
            Assert.IsFalse(SaveSystem.Instance.Data.ftueCompleted);
            var coinsBefore = SaveSystem.Instance.Data.coins;

            var bot = new TutorialBot(director);
            yield return bot.Run(BotTimeoutSeconds);

            Assert.IsNull(bot.Failure, bot.Failure);
            for (var i = 0; i < TutorialSteps.StepCount; i++)
                Assert.AreEqual((TutorialStepId)i, bot.Visited[i], $"Thứ tự bước sai ở vị trí {i}: {string.Join(",", bot.Visited)}");

            yield return WaitForScene(SceneId.Hub);
            Assert.IsTrue(SaveSystem.Instance.Data.ftueCompleted, "Hoàn thành FTUE phải ghi ftueCompleted.");
            StringAssert.Contains("\"ftueCompleted\":true", SaveText());
            Assert.AreEqual(coinsBefore, SaveSystem.Instance.Data.coins, "Tutorial không được cộng coin vào save.");
            Debug.Log($"[TutorialBot] Xong FTUE: {bot.Launches} lần phóng, thứ tự {string.Join(",", bot.Visited)}.");
            AssertNoErrors();

            yield return Reboot();
            yield return WaitForScene(SceneId.Hub); // lần sau vào thẳng Hub
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Ftue_DeathResetsStep_NoReviveOrGameOver()
        {
            yield return EnterTutorial();
            var director = Object.FindObjectOfType<TutorialDirector>();
            var coinsBefore = SaveSystem.Instance.Data.coins;

            var bot = new TutorialBot(director) { StopAt = TutorialStepId.Stomp };
            yield return bot.Run(BotTimeoutSeconds);
            Assert.IsNull(bot.Failure, bot.Failure);
            Assert.AreEqual(TutorialStepId.Stomp, director.Flow.Current.id);

            var life = director.Life;
            var respawnsBefore = director.RespawnCount;
            life.Die(DeathCause.Fall);
            Assert.IsTrue(life.IsDead);
            yield return WaitUntil(() => director.RespawnCount > respawnsBefore && !director.Respawning,
                () => $"Không đặt lại player sau khi chết. respawning={director.Respawning} count={director.RespawnCount} dead={life.IsDead} " +
                      $"timeScale={Time.timeScale} flowRunning={director.Flow.IsRunning} step={director.Flow.Index}");

            Assert.IsFalse(life.IsDead);
            Assert.AreEqual(TutorialStepId.Stomp, director.Flow.Current.id, "Chết không được đổi bước.");
            var zone = TutorialZone.Find(director.Flow.Current.respawnZoneId);
            Assert.IsNotNull(zone);
            Assert.Less(Vector2.Distance(life.transform.position, zone.RespawnPoint), 0.6f, "Phải về bục của bước trước (Z7).");
            Assert.AreEqual(director.Launcher.Charges.Max, director.Launcher.Charges.Remaining, "Đặt lại phải hồi đầy lượt.");
            Assert.IsNull(Object.FindObjectOfType<Poinpy.UI.RevivePanel>(true), "Scene Tutorial không được có bảng hồi sinh.");
            Assert.IsNull(Object.FindObjectOfType<Poinpy.UI.GameOverPanel>(true), "Scene Tutorial không được có Game Over.");
            Assert.AreEqual(coinsBefore, SaveSystem.Instance.Data.coins);
            AssertNoErrors();
        }
    }
}
