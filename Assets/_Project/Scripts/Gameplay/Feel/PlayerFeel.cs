using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Juice phía người chơi: squash &amp; stretch của child <c>Visual</c> (chỉ đổi <c>localScale</c> hình, KHÔNG đụng collider/rigidbody)
    /// và báo va chạm đất (<see cref="GameEvents.PlayerImpact"/>) kèm tốc độ rơi.
    /// Nén dần khi kéo ngắm (theo lực), kéo dài khi phóng/dậm, bẹp rồi bật lại khi đáp. Chân là gốc của Visual (sprite pivot đáy)
    /// nên chân luôn đứng yên trên đất khi co giãn.
    /// <see cref="FeelDirector"/> gắn vào player lúc chạy nếu prefab chưa có.
    /// </summary>
    [RequireComponent(typeof(PlayerLauncher), typeof(PlayerGroundSensor), typeof(PlayerLife))]
    public class PlayerFeel : MonoBehaviour
    {
        private readonly SquashSpring spring = new SquashSpring();
        private readonly FallSpeedTracker fall = new FallSpeedTracker();

        private PlayerLauncher launcher;
        private PlayerGroundSensor ground;
        private PlayerLife life;
        private PlayerDive dive;
        private Rigidbody2D rb;
        private Collider2D body;
        private Transform visual;
        private Vector3 baseScale = Vector3.one;
        private bool horizontal;
        private bool pendingLand;
        private bool pendingDiveImpact;

        /// <summary>Hệ số scale hiện tại áp lên Visual (test).</summary>
        public Vector2 CurrentSquash { get; private set; } = Vector2.one;
        public Transform Visual => visual;

        private void Awake()
        {
            launcher = GetComponent<PlayerLauncher>();
            ground = GetComponent<PlayerGroundSensor>();
            life = GetComponent<PlayerLife>();
            dive = GetComponent<PlayerDive>();
            rb = GetComponent<Rigidbody2D>();
            body = GetComponent<Collider2D>();
            var sprite = GetComponentInChildren<SpriteRenderer>();
            if (sprite != null) visual = sprite.transform;
            if (visual != null) baseScale = visual.localScale;
        }

        private void OnEnable()
        {
            launcher.Launched += OnLaunched;
            ground.Landed += OnLanded;
            life.Respawned += OnRespawned;
            GameEvents.EnemyKilled += OnStomp;
            if (dive != null)
            {
                dive.DiveStarted += OnDiveStarted;
                dive.Impacted += OnDiveImpacted;
            }
        }

        private void OnDisable()
        {
            launcher.Launched -= OnLaunched;
            ground.Landed -= OnLanded;
            life.Respawned -= OnRespawned;
            GameEvents.EnemyKilled -= OnStomp;
            if (dive != null)
            {
                dive.DiveStarted -= OnDiveStarted;
                dive.Impacted -= OnDiveImpacted;
            }
            ResetVisual();
        }

        private void OnLaunched(bool fromGround)
        {
            var feel = FeelConfig.Current;
            horizontal = SquashMath.IsHorizontalLaunch(launcher.LastLaunchVelocity);
            spring.Kick(-feel.squashLaunchStretch);
        }

        private void OnDiveStarted()
        {
            horizontal = false;
            spring.Kick(-FeelConfig.Current.squashLaunchStretch * 0.6f);
        }

        private void OnDiveImpacted() => pendingDiveImpact = true;

        // Landed và Impacted bắn trong cùng bước vật lý, thứ tự không đảm bảo → gom lại xử lý ở Update kế tiếp.
        private void OnLanded() => pendingLand = true;

        private void OnStomp(Vector3 position)
        {
            horizontal = false;
            spring.Kick(FeelConfig.Current.squashLandMin); // nhún nhẹ khi dẫm
            pendingDiveImpact = false;
        }

        private void OnRespawned()
        {
            spring.Reset();
            fall.Clear();
            pendingLand = pendingDiveImpact = false;
        }

        private void FixedUpdate()
        {
            if (life.IsDead || !rb.simulated) return;
            if (!ground.IsGrounded) fall.Record(rb.velocity.y);
        }

        private void Update()
        {
            if (pendingLand)
            {
                pendingLand = false;
                OnImpact();
            }
            if (TimeScaleService.Paused || visual == null) return;

            var feel = FeelConfig.Current;
            float target;
            if (life.IsDead) target = 0f;
            else if (dive != null && dive.IsDiving) target = -feel.squashLaunchStretch * 0.6f;
            else target = SquashMath.ForAim(launcher.AimStrength, feel.squashAimMax);
            horizontal &= !launcher.IsAiming;
            spring.Step(Time.unscaledDeltaTime, target, feel.squashSpringOmega, feel.squashSpringDamping);
        }

        private void OnImpact()
        {
            var feel = FeelConfig.Current;
            var speed = fall.Peak;
            var dived = pendingDiveImpact;
            pendingDiveImpact = false;
            fall.Clear();
            horizontal = false;
            spring.Kick(dived ? feel.squashDiveLand
                : SquashMath.ForLanding(speed, feel.squashLandMin, feel.squashLandMax, feel.squashLandRefSpeed));
            var bounds = body != null ? body.bounds : new Bounds(transform.position, Vector3.zero);
            var feet = new Vector3(bounds.center.x, body != null ? bounds.min.y : transform.position.y, transform.position.z);
            GameEvents.RaisePlayerImpact(feet, speed, dived);
        }

        // Chạy sau Animator (animator chỉ đổi sprite, không đụng scale) để hình luôn lấy từ lò xo của frame này.
        private void LateUpdate()
        {
            if (visual == null) return;
            CurrentSquash = SquashMath.Scale(spring.Value, horizontal);
            visual.localScale = new Vector3(baseScale.x * CurrentSquash.x, baseScale.y * CurrentSquash.y, baseScale.z);
        }

        private void ResetVisual()
        {
            spring.Reset();
            CurrentSquash = Vector2.one;
            if (visual != null) visual.localScale = baseScale;
        }
    }
}
