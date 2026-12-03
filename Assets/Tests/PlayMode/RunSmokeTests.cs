using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Run;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Poinpy.Tests.PlayMode
{
    /// <summary>
    /// Smoke test đường đi thật: Boot → Hub → (RunLauncher) → Game. Fail nếu có bất kỳ LogType.Error/Exception/Assert.
    /// Bắt lỗi thứ tự khởi tạo (Awake/Start) mà EditMode test không thấy.
    /// </summary>
    public class RunSmokeTests
    {
        private const float SceneTimeout = 10f;
        private const float RunSeconds = 3f;

        private readonly List<string> errors = new List<string>();
        private string savePath;
        private byte[] saveBackup;

        [SetUp]
        public void SetUp()
        {
            errors.Clear();
            LogAssert.ignoreFailingMessages = true; // tự gom lỗi bên dưới để báo gộp, đủ nội dung
            Application.logMessageReceived += OnLog;
#if UNITY_EDITOR
            // Hook "Play From Boot" của editor ghi scene đang mở (InitTestScene) làm scene quay lại → Bootstrap sẽ bỏ qua Hub.
            UnityEditor.SessionState.EraseString(Bootstrap.EditorReturnSceneKey);
#endif

            // Thắng run sẽ chốt thưởng vào save thật: sao lưu rồi trả lại sau test.
            savePath = Path.Combine(Application.persistentDataPath, SaveStore.FileName);
            saveBackup = File.Exists(savePath) ? File.ReadAllBytes(savePath) : null;
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= OnLog;
            LogAssert.ignoreFailingMessages = false;
            Time.timeScale = 1f;
            RunLauncher.Clear();

            if (saveBackup != null) File.WriteAllBytes(savePath, saveBackup);
            else if (File.Exists(savePath)) File.Delete(savePath);
        }

        private void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                errors.Add($"[{type}] {condition}\n{stackTrace}");
        }

        private void AssertNoErrors() =>
            Assert.IsEmpty(errors, "Log lỗi trong lúc chạy:\n" + string.Join("\n---\n", errors));

        private static IEnumerator WaitForScene(string name)
        {
            var t = 0f;
            while (SceneManager.GetActiveScene().name != name)
            {
                t += Time.unscaledDeltaTime;
                Assert.Less(t, SceneTimeout, $"Quá {SceneTimeout}s mà chưa vào scene {name} (đang ở {SceneManager.GetActiveScene().name}).");
                yield return null;
            }
            yield return null; // để Start() của scene chạy xong
        }

        /// <summary>Boot → Hub → Game đúng như nút Play ở Hub (RunLauncher.Begin rồi SceneLoader.Load).</summary>
        private static IEnumerator EnterGameFromHub()
        {
            // Hook "Play From Boot" của editor đã chạy Boot trước khi test bắt đầu (Bootstrap sống qua DontDestroyOnLoad,
            // nạp lại Boot chỉ tạo bản trùng tự huỷ). Chưa có Bootstrap (chạy ngoài editor) thì tự đi từ Boot.
            if (Bootstrap.Instance == null)
                SceneManager.LoadScene(SceneId.Boot.ToString());
            else
                Assert.IsTrue(SceneLoader.Load(SceneId.Hub), "SceneLoader.Load(Hub) trả về false.");
            yield return WaitForScene(SceneId.Hub.ToString());

            RunLauncher.Begin(Bootstrap.Balance);
            Assert.IsTrue(SceneLoader.Load(SceneId.Game), "SceneLoader.Load(Game) trả về false.");
            yield return WaitForScene(SceneId.Game.ToString());
        }

        private static IEnumerator WaitUntil(System.Func<bool> condition, string what)
        {
            var t = 0f;
            while (!condition())
            {
                t += Time.unscaledDeltaTime;
                Assert.Less(t, SceneTimeout, $"Quá {SceneTimeout}s: {what}");
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator BootHubGame_RunsThreeSeconds_NoErrors()
        {
            yield return EnterGameFromHub();

            var director = Object.FindObjectOfType<RunDirector>();
            Assert.IsNotNull(director, "Scene Game không có RunDirector.");

            var t = 0f;
            while (t < RunSeconds)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }

            Assert.IsNotNull(director.Stage, "Ải đầu chưa được dựng.");
            Assert.IsFalse(director.Transitioning, "Ải đầu vẫn đang chuyển cảnh sau 3 giây.");
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator ForcedPortals_FourTimes_ReachRunComplete_NoErrors()
        {
            yield return EnterGameFromHub();

            var director = Object.FindObjectOfType<RunDirector>();
            Assert.IsNotNull(director, "Scene Game không có RunDirector.");
            yield return WaitUntil(() => director.Stage != null && !director.Transitioning, "ải đầu chưa sẵn sàng.");

            var stages = director.Run.StageCount;
            for (var i = 1; i <= stages; i++)
            {
                GameEvents.RaisePortalReached();
                if (i < stages)
                {
                    var expected = i;
                    yield return WaitUntil(() => !director.Transitioning && director.Run.StageIndex == expected,
                        $"chưa sang ải {expected}.");
                    yield return null;
                }
                else
                {
                    yield return WaitUntil(() => director.Run.Finished, "run chưa kết thúc sau Portal cuối.");
                }
            }

            Assert.IsTrue(director.Run.Won, "Qua Portal ải cuối mà run không ở trạng thái thắng.");
            yield return null;
            yield return null;
            AssertNoErrors();
        }
    }
}
