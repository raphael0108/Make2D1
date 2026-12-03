using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>Fruit Coin (trigger): coin trực tiếp, không cộng điểm (#16). Hình xoay do <see cref="SpriteFlipbook"/>.</summary>
    public class CoinPickup : MonoBehaviour
    {
        private bool collected;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (collected) return;
            var life = other.GetComponentInParent<PlayerLife>();
            if (life == null || life.IsDead) return;

            collected = true;
            GameEvents.RaiseCoinCollected(transform.position);
            Destroy(gameObject);
        }
    }
}
