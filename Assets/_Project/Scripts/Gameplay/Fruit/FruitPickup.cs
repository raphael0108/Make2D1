using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>Quả (trigger): hồi lần phóng (#13), cộng điểm qua <see cref="GameEvents.FruitCollected"/>, nhấp nhô nhẹ.</summary>
    public class FruitPickup : MonoBehaviour
    {
        [SerializeField] private FruitType type;
        [SerializeField] private float bobAmplitude = 0.1f;
        [SerializeField] private float bobSpeed = 2f;

        private Vector3 basePosition;
        private float phase;
        private bool collected;

        private void Start()
        {
            basePosition = transform.position;
            phase = Random.value * Mathf.PI * 2f;
        }

        private void Update()
        {
            transform.position = basePosition + Vector3.up * (Mathf.Sin(Time.time * bobSpeed + phase) * bobAmplitude);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (collected) return;
            var launcher = other.GetComponentInParent<PlayerLauncher>();
            if (launcher == null) return;
            var life = launcher.GetComponent<PlayerLife>();
            if (life != null && life.IsDead) return;

            collected = true;
            var balance = GameContext.Balance;
            launcher.RefillCharges(balance != null ? balance.launchRefillOnFruit : 1);
            GameEvents.RaiseFruitCollected(type, transform.position);
            Destroy(gameObject);
        }
    }
}
