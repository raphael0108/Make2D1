using System;
using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Đáp xuống mặt trên đất/platform theo <see cref="LandingRules"/>; kiểm tra bằng <see cref="Rigidbody2D.GetContacts(ContactFilter2D, ContactPoint2D[])"/>
    /// + pháp tuyến (port từ PlayerController cũ). Bỏ qua một khoảng ngắn sau khi phóng để lần phóng ngang
    /// không bị tính là "vẫn chạm đất".
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerGroundSensor : MonoBehaviour
    {
        [SerializeField] private LayerMask groundMask;
        [SerializeField] private Collider2D bodyCollider;
        [Tooltip("Giây bỏ qua mặt đất sau khi phóng.")]
        [SerializeField] private float graceAfterLaunch = 0.1f;

        private readonly ContactPoint2D[] contacts = new ContactPoint2D[8];
        private Rigidbody2D rb;
        private ContactFilter2D filter;
        private float ignoreUntil;
        private float normalThreshold = 0.5f;
        private float maxVerticalSpeed = 0.05f;
        private float surfaceTolerance = 0.05f;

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

        private void Start()
        {
            var balance = Poinpy.Core.GameContext.Balance;
            if (balance == null) return;
            normalThreshold = balance.landingNormalThreshold;
            maxVerticalSpeed = balance.landingMaxVerticalSpeed;
            surfaceTolerance = balance.landingSurfaceTolerance;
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
            var count = rb.GetContacts(filter, contacts);
            // Chân = đáy collider (prefab đặt đáy collider trùng đáy pixel đặc của sprite, GDD §10 #38).
            var feetY = bodyCollider != null ? bodyCollider.bounds.min.y : rb.position.y;
            var vy = rb.velocity.y;
            for (var i = 0; i < count; i++)
            {
                var c = contacts[i];
                if (LandingRules.IsLanding(vy, c.normal.y, feetY, c.point.y, normalThreshold, maxVerticalSpeed, surfaceTolerance))
                    return true;
            }
            return false;
        }
    }
}
