using System;
using System.Collections;
using UnityEngine;

namespace Poinpy.Core
{
    /// <summary>Quảng cáo giả: hiện panel "Đang xem video" trong <see cref="watchSeconds"/> giây thời gian thật rồi báo thành công.</summary>
    public class FakeRewardedAd : MonoBehaviour, IRewardedAdService
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private float watchSeconds = 1.5f;

        public bool IsShowing { get; private set; }

        private void Awake()
        {
            if (panel != null) panel.SetActive(false);
        }

        public void Show(Action onRewarded, Action onFailed)
        {
            if (IsShowing)
            {
                onFailed?.Invoke();
                return;
            }
            StartCoroutine(Watch(onRewarded));
        }

        private IEnumerator Watch(Action onRewarded)
        {
            IsShowing = true;
            if (panel != null) panel.SetActive(true);
            yield return new WaitForSecondsRealtime(watchSeconds);
            if (panel != null) panel.SetActive(false);
            IsShowing = false;
            onRewarded?.Invoke();
        }

        private void OnDisable()
        {
            IsShowing = false;
            if (panel != null) panel.SetActive(false);
        }
    }
}
