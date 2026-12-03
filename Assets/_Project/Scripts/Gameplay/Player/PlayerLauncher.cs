using System;
using Poinpy.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Solo (§2): chạm giữ → kéo để ngắm (đường ngắm + slow-mo) → thả để phóng ngược hướng kéo. Không có dây.
    /// Lõi phóng: kẹp độ kéo, đặt thẳng <c>rb.velocity</c> theo <see cref="LaunchMath"/> (độ cao đỉnh → v = sqrt(2·g·h)).
    /// Độ kéo đo trên màn hình rồi quy ra units, nên camera trôi trong lúc ngắm không làm lệch hướng.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(PlayerGroundSensor), typeof(PlayerLife))]
    public class PlayerLauncher : MonoBehaviour
    {
        private const int MouseId = -1;
        private const int NoPointer = int.MinValue;

        [SerializeField] private AimTrajectoryView aimView;
        [SerializeField] private Collider2D bodyCollider;

        private Rigidbody2D rb;
        private PlayerGroundSensor ground;
        private PlayerLife life;
        private GameBalance balance;
        private Camera cam;

        private int pointerId = NoPointer;
        private Vector2 startScreen;
        private Vector2 currentScreen;

        public LaunchCharges Charges { get; private set; }
        public bool IsAiming => pointerId != NoPointer;
        /// <summary>Hệ số lực từ buff (skin Epic +5%, roguelike +10%/lần – #30). Phase 1 = 1.</summary>
        public float ForceMultiplier { get; set; } = 1f;
        public bool InputEnabled { get; set; } = true;

        /// <summary>Tham số: phóng từ mặt đất?</summary>
        public event Action<bool> Launched;
        public event Action AimStarted;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            ground = GetComponent<PlayerGroundSensor>();
            life = GetComponent<PlayerLife>();
            if (bodyCollider == null) bodyCollider = GetComponent<Collider2D>();
        }

        private void Start()
        {
            balance = GameContext.Balance;
            cam = Camera.main;
            Charges = new LaunchCharges(balance != null ? balance.maxAirLaunches : 2);
            if (balance != null)
            {
                rb.gravityScale = balance.playerGravityScale;
                rb.mass = balance.playerMass;
            }

            ground.Landed += OnLanded;
            life.Respawned += OnRespawned;
            life.Died += _ => CancelAim();
        }

        private void OnDestroy()
        {
            if (ground != null) ground.Landed -= OnLanded;
            if (life != null) life.Respawned -= OnRespawned;
        }

        private void OnDisable() => CancelAim();

        public bool CanLaunch => ground.IsGrounded && !(balance != null && balance.groundLaunchConsumesCharge)
                                 || Charges.HasCharge;

        /// <summary>Áp luật hồi lượt (#34). Landing đi qua <see cref="OnLanded"/>, nên chỉ Stomp cần gọi từ ngoài.</summary>
        public void ApplyRefill(RefillSource source)
        {
            LaunchRefillRules.Apply(source, Charges, balance != null ? balance.launchRefillOnKill : 1);
        }

        private void OnLanded()
        {
            // Landing hồi đầy + reset combo (StageSession nghe PlayerLanded).
            if (LaunchRefillRules.Apply(RefillSource.Landing, Charges, 0))
                GameEvents.RaisePlayerLanded();
        }

        private void OnRespawned()
        {
            CancelAim();
            ground.ResetState();
            Charges.RefillAll();
        }

        private void Update()
        {
            if (balance == null || cam == null) return;
            if (life.IsDead || !InputEnabled || TimeScaleService.Paused)
            {
                CancelAim();
                return;
            }

            if (Input.touchCount > 0 || (IsAiming && pointerId != MouseId)) HandleTouches();
            else HandleMouse();

            if (IsAiming) UpdateAimView();
        }

        private void HandleTouches()
        {
            for (var i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                if (!IsAiming && t.phase == TouchPhase.Began)
                {
                    TryBeginAim(t.fingerId, t.position);
                }
                else if (IsAiming && t.fingerId == pointerId)
                {
                    currentScreen = t.position;
                    if (t.phase == TouchPhase.Ended) Release();
                    else if (t.phase == TouchPhase.Canceled) CancelAim();
                }
            }

            // Ngón đang ngắm biến mất mà không có Ended (mất focus…) → huỷ.
            if (IsAiming && pointerId != MouseId && !TouchStillDown(pointerId)) CancelAim();
        }

        private static bool TouchStillDown(int fingerId)
        {
            for (var i = 0; i < Input.touchCount; i++)
                if (Input.GetTouch(i).fingerId == fingerId) return true;
            return false;
        }

        private void HandleMouse()
        {
            if (!IsAiming && Input.GetMouseButtonDown(0))
            {
                TryBeginAim(MouseId, Input.mousePosition);
            }
            else if (IsAiming && pointerId == MouseId)
            {
                currentScreen = Input.mousePosition;
                if (Input.GetMouseButtonUp(0) || !Input.GetMouseButton(0)) Release();
            }
        }

        private void TryBeginAim(int id, Vector2 screenPos)
        {
            if (!CanLaunch || IsPointerOverUi(id)) return;

            pointerId = id;
            startScreen = currentScreen = screenPos;
            TimeScaleService.SetSlowMo(balance.aimSlowMoScale);
            AimStarted?.Invoke();
            UpdateAimView();
        }

        private static bool IsPointerOverUi(int id)
        {
            var es = EventSystem.current;
            if (es == null) return false;
            return id == MouseId ? es.IsPointerOverGameObject() : es.IsPointerOverGameObject(id);
        }

        /// <summary>Vector phóng (ngược hướng kéo) theo units, đã kẹp ở maxDragDistance.</summary>
        private Vector2 DragVector()
        {
            var pixelsPerUnit = Screen.height / (2f * cam.orthographicSize);
            var drag = (startScreen - currentScreen) / pixelsPerUnit;
            return Vector2.ClampMagnitude(drag, balance.maxDragDistance);
        }

        /// <summary>Vận tốc phóng: hướng = vector kéo, độ lớn theo độ cao đỉnh (GDD §10 #31). Không phụ thuộc mass.</summary>
        private Vector2 LaunchVelocity(Vector2 drag)
        {
            if (drag.sqrMagnitude < 0.000001f) return Vector2.zero;
            var gravity = Mathf.Abs(Physics2D.gravity.y) * rb.gravityScale;
            var speed = LaunchMath.SpeedForDrag(drag.magnitude, balance.minDragDistance, balance.maxDragDistance,
                balance.minLaunchHeight, balance.maxLaunchHeight, gravity, ForceMultiplier);
            return drag.normalized * speed;
        }

        private Vector2 LaunchOrigin => bodyCollider != null ? (Vector2)bodyCollider.bounds.center : rb.position;

        private void UpdateAimView()
        {
            if (aimView == null) return;
            var drag = DragVector();
            var valid = drag.magnitude >= balance.minDragDistance;
            var startWorld = (Vector2)cam.ScreenToWorldPoint(startScreen);
            aimView.Show(LaunchOrigin, LaunchVelocity(drag), rb.gravityScale * Physics2D.gravity,
                startWorld, startWorld - drag, balance.maxDragDistance, valid,
                balance.trajectoryPoints, balance.trajectoryTimeStep);
        }

        private void Release()
        {
            var drag = DragVector();
            EndAim();
            if (drag.magnitude < balance.minDragDistance) return;
            Launch(drag);
        }

        private void Launch(Vector2 drag)
        {
            var fromGround = ground.IsGrounded;
            var free = fromGround && !balance.groundLaunchConsumesCharge;
            if (!free && !Charges.TryConsume()) return;

            rb.velocity = LaunchVelocity(drag);
            ground.SuppressAfterLaunch();

            Launched?.Invoke(fromGround);
            GameEvents.RaisePlayerLaunched(fromGround);
        }

        public void CancelAim()
        {
            if (!IsAiming) return;
            EndAim();
        }

        private void EndAim()
        {
            pointerId = NoPointer;
            TimeScaleService.ClearSlowMo();
            if (aimView != null) aimView.Hide();
        }

        /// <summary>Hướng đang ngắm (để quay mặt nhân vật), zero nếu không ngắm.</summary>
        public Vector2 AimDirection => IsAiming && balance != null && cam != null ? DragVector() : Vector2.zero;
    }
}
