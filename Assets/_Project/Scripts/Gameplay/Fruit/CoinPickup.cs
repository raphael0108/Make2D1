using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>Fruit Coin (trigger): coin trực tiếp, không cộng điểm (#16). Hình xoay do <see cref="SpriteFlipbook"/>.</summary>
    public class CoinPickup : MonoBehaviour, IMagnetic
    {
        private bool collected;

        public Vector3 Position => transform.position;

        public void PullTo(Vector3 position) => transform.position = position;

        private void OnEnable() => MagnetRegistry.Register(this);

        private void OnDisable() => MagnetRegistry.Unregister(this);

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (collected) return;
            var life = other.GetComponentInParent<PlayerLife>();
            if (life == null || life.IsDead) return;

            collected = true;
            var launcher = other.GetComponentInParent<PlayerLauncher>();
            GameEvents.RaiseCoinCollected(launcher != null ? launcher.PlayerIndex : 0, transform.position);
            Destroy(gameObject);
        }
    }
}
