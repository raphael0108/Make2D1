using Cinemachine;
using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>Đặt cỡ camera theo GameBalance; khi hồi sinh báo Cinemachine biết target vừa dịch chuyển (không lướt qua).</summary>
    public class GameCameraRig : MonoBehaviour
    {
        [SerializeField] private CinemachineVirtualCamera vcam;
        [SerializeField] private Transform target;

        private Vector3 lastTargetPosition;

        private void Start()
        {
            var balance = GameContext.Balance;
            if (vcam != null && balance != null) vcam.m_Lens.OrthographicSize = balance.cameraOrthoSize;
            if (target != null) lastTargetPosition = target.position;
        }

        private void OnEnable() => GameEvents.PlayerRespawned += OnRespawned;

        private void OnDisable() => GameEvents.PlayerRespawned -= OnRespawned;

        private void LateUpdate()
        {
            if (target != null) lastTargetPosition = target.position;
        }

        private void OnRespawned()
        {
            if (vcam == null || target == null) return;
            vcam.OnTargetObjectWarped(target, target.position - lastTargetPosition);
            lastTargetPosition = target.position;
        }
    }
}
