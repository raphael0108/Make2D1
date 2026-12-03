using System;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    /// <summary>Bảng tạm dừng: Tiếp tục / Chơi lại / Về sảnh.</summary>
    public class PausePanel : MonoBehaviour
    {
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button homeButton;

        public event Action ResumeClicked;
        public event Action RestartClicked;
        public event Action HomeClicked;

        private void Awake()
        {
            resumeButton.onClick.AddListener(() => ResumeClicked?.Invoke());
            restartButton.onClick.AddListener(() => RestartClicked?.Invoke());
            homeButton.onClick.AddListener(() => HomeClicked?.Invoke());
        }

        public void Show() => gameObject.SetActive(true);

        public void Hide() => gameObject.SetActive(false);
    }
}
