using System;
using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Kiểm tra đứng trên đất/platform bằng <see cref="Rigidbody2D.GetContacts(ContactFilter2D, ContactPoint2D[])"/>
    /// + pháp tuyến (port từ PlayerController cũ). Bỏ qua một khoảng ngắn sau khi phóng để lần phóng ngang
    /// không bị tính là "vẫn chạm đất".
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerGroundSensor : MonoBehaviour
    {
        private const float MinUpNormal = 0.5f;
        private const float MaxRisingSpeed = 0.05f;

        [SerializeField] private LayerMask groundMask;
        [SerializeField] private Collider2D bodyCollider;
        [Tooltip("Giây bỏ qua mặt đất sau khi phóng.")]
        [SerializeField] private float graceAfterLaunch = 0.1f;

        private readonly ContactPoint2D[] contacts = new ContactPoint2D[8];
        private Rigidbody2D rb;
        private ContactFilter2D filter;
        private float ignoreUntil;

        public bool IsGrounded { get; private set; }
        public LayerMask GroundMask => groundMask;

        /// <summary>Chuyển từ trên không → chạm đất.</summary>
        public event Action Landed;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            if (bodyCollider == null) bodyCollider = GetComponent<Collider2D>();
            filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(groundMask);
        }

        public void SuppressAfterLaunch()
        {
            ignoreUntil = Time.time + graceAfterLaunch;
            IsGrounded = false;
        }

        /// <summary>Đặt lại trạng thái (hồi sinh/teleport) mà không bắn <see cref="Landed"/>.</summary>
        public void ResetState()
        {
            IsGrounded = false;
            ignoreUntil = 0f;
        }

        private void FixedUpdate()
        {
            var was = IsGrounded;
            IsGrounded = Time.time >= ignoreUntil && rb.simulated && CheckContacts();
            if (IsGrounded && !was) Landed?.Invoke();
        }

        private bool CheckContacts()
        {
            if (rb.velocity.y > MaxRisingSpeed) return false;

            var count = rb.GetContacts(filter, contacts);
            var feetY = bodyCollider != null ? bodyCollider.bounds.center.y : rb.position.y;
            for (var i = 0; i < count; i++)
            {
                var c = contacts[i];
                if (c.normal.y > MinUpNormal && c.point.y < feetY) return true;
            }
            return false;
        }
    }
}
