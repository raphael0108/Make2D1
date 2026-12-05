using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    /// <summary>Hộp xác nhận Có/Không dùng chung (vd. "Mua Panda với 2000 xu?").</summary>
    [RequireComponent(typeof(PopupAnimator))]
    public class ConfirmPopup : MonoBehaviour
    {
        [SerializeField] private TMP_Text message;
        [SerializeField] private Button yesButton;
        [SerializeField] private Button noButton;

        private PopupAnimator animator;
        private Action onYes;
        private bool wired;

        public bool IsOpen => gameObject.activeSelf;

        private void Wire()
        {
            if (wired) return;
            wired = true;
            animator = GetComponent<PopupAnimator>();
            yesButton.onClick.AddListener(Yes);
            noButton.onClick.AddListener(Close);
        }

        public void Show(string text, Action yes)
        {
            Wire();
            message.text = text;
            onYes = yes;
            animator.Open();
        }

        public void Close()
        {
            Wire();
            onYes = null;
            animator.Close();
        }

        private void Yes()
        {
            var callback = onYes;
            Close();
            callback?.Invoke();
        }
    }
}
