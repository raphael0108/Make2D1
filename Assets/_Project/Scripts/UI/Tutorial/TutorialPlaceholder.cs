using Poinpy.Core;
using Poinpy.Run;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    /// <summary>
    /// Scene Tutorial tạm của Phiên 4a: chỉ có nút "Hoàn thành" và "Bỏ qua" để luồng Boot → Tutorial → Hub chạy được.
    /// Phiên 4b thay bằng <c>TutorialDirector</c> + Intro Stage.
    /// </summary>
    public class TutorialPlaceholder : MonoBehaviour
    {
        [SerializeField] private Button completeButton;
        [SerializeField] private Button skipButton;

        public TutorialMode Mode { get; private set; }

        private void Awake()
        {
            TutorialLauncher.TryConsume(out var request);
            Mode = request.Mode;
            if (completeButton != null) completeButton.onClick.AddListener(Finish);
            if (skipButton != null) skipButton.onClick.AddListener(Finish);
        }

        /// <summary>Kết thúc tutorial: mode Ftue ghi <c>ftueCompleted</c> (JSON + PlayerPrefs) rồi về Hub; Lesson/Replay không ghi save.</summary>
        public void Finish()
        {
            if (Mode == TutorialMode.Ftue && SaveSystem.Instance != null) SaveSystem.Instance.SetFtueCompleted(true);
            else if (Mode != TutorialMode.Ftue) HubLaunchIntent.RequestTutorialHub();
            SceneLoader.Load(SceneId.Hub);
        }
    }
}
