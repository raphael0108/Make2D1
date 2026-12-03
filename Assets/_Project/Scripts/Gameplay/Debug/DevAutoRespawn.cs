using System.Collections;
using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>TẠM (thay bằng RevivePanel ở phiên 2): chết → chờ N giây thật → hồi sinh tại <see cref="RespawnService"/>.</summary>
    public class DevAutoRespawn : MonoBehaviour
    {
        [SerializeField] private PlayerLife life;
        [SerializeField] private RespawnService respawn;

        private void OnEnable()
        {
            if (life != null) life.Died += OnDied;
        }

        private void OnDisable()
        {
            if (life != null) life.Died -= OnDied;
        }

        private void OnDied(DeathCause cause) => StartCoroutine(RespawnRoutine());

        private IEnumerator RespawnRoutine()
        {
            var balance = GameContext.Balance;
            yield return new WaitForSecondsRealtime(balance != null ? balance.devAutoRespawnDelay : 1f);
            life.RespawnAt(respawn.Point, balance != null ? balance.reviveInvulnerableSeconds : 2f);
        }
    }
}
