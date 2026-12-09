using Poinpy.Core;
using Poinpy.Gameplay;
using UnityEngine;

namespace Poinpy.Coop
{
    /// <summary>
    /// Dây đàn hồi nối hai người chơi (PHASE5_PLAN §3.3): <see cref="DistanceJoint2D"/> (maxDistanceOnly) ở độ dài tối đa hiệu dụng
    /// + lò xo giảm chấn khi vượt độ dài bắt đầu căng + neo khối lượng + tự cuộn kéo người treo lên. Luật tính ở <see cref="RopeRules"/>;
    /// mọi cập nhật vật lý ở <c>FixedUpdate</c>. Điểm neo dây = tâm collider thân (chung mọi skin).
    /// <list type="bullet">
    /// <item><b>Neo:</b> người đứng đất khi người kia không đứng đất → khối lượng ×<c>coopRopeAnchorMassRatio</c>; nếu người kia treo DƯỚI neo thì neo không nhận lực lò xo
    /// (người kia cũng bị kéo, không bị "kéo ngược") và vận tốc ngang bị giữ 0 (vật liệu ma sát 0 của player sẽ trượt nếu không giữ).</item>
    /// <item><b>Cuộn:</b> neo + người kia treo (dây căng) đủ <c>coopRopeReelDelay</c> → đặt vận tốc người treo hướng về neo = <c>coopRopeReelSpeed</c>
    /// tới khi họ đáp đất; độ dài joint bám theo.</item>
    /// </list>
    /// </summary>
    public sealed class RopeLink : MonoBehaviour
    {
        private const float MinJointDistance = 0.1f;

        private sealed class End
        {
            public PlayerHandle Handle;
            public Rigidbody2D Body;
            public Collider2D Collider;
            public PlayerGroundSensor Ground;
            public float BaseMass;

            public Vector2 Anchor => Collider != null ? (Vector2)Collider.bounds.center : Body.position;
            public bool Alive => !Handle.Life.IsDead && Body.simulated;
        }

        private End a;
        private End b;
        private GameBalance balance;
        private DistanceJoint2D joint;
        private float hangSeconds;
        private float length;
        private bool reelLatched;
        private End pinned;
        private Vector2 pinnedPosition;

        /// <summary>Buff RopeRange cộng dồn (tỉ lệ, 0.2 = +20%); đã bị chặn ở trần bởi <c>RunBuffs</c>.</summary>
        public float RangeBonus { get; set; }

        public RopeTension Tension { get; private set; }
        public float Distance { get; private set; }
        /// <summary>Độ dài giới hạn hiện tại của joint (nhỏ hơn tối đa khi đang cuộn).</summary>
        public float CurrentLength => length;
        public bool IsReeling { get; private set; }
        public float MaxLength => RopeRules.EffectiveMaxLength(balance.coopRopeMaxLength, RangeBonus);
        public float SlackLength => RopeRules.EffectiveSlackLength(balance.coopRopeSlackLength, balance.coopRopeMaxLength, RangeBonus);
        public Vector2 AnchorA => a.Anchor;
        public Vector2 AnchorB => b.Anchor;
        /// <summary>Cả hai đang sống (dây chỉ hoạt động khi đó).</summary>
        public bool Active { get; private set; }

        /// <summary>Người <paramref name="index"/> (0/1) đang treo trên dây: dây căng, bản thân không đứng đất, người kia đang là neo.</summary>
        public bool IsHanging(int index) => index == 0 ? HangingA : HangingB;
        /// <summary>Người <paramref name="index"/> đang là điểm neo (đứng đất khi người kia không đứng đất).</summary>
        public bool IsAnchor(int index) => index == 0 ? AnchorIsA : AnchorIsB;
        /// <summary>Dây đang giữ người <paramref name="index"/> (người kia neo + dây căng) – không chết vì rơi vực.</summary>
        public bool IsHeld(int index) => Active && IsHanging(index);

        private bool AnchorIsA => Active && a.Ground.IsGrounded && !b.Ground.IsGrounded;
        private bool AnchorIsB => Active && b.Ground.IsGrounded && !a.Ground.IsGrounded;
        private bool HangingA => AnchorIsB && Tension == RopeTension.Taut;
        private bool HangingB => AnchorIsA && Tension == RopeTension.Taut;

        public static RopeLink Create(PlayerHandle first, PlayerHandle second, GameBalance balance)
        {
            var go = new GameObject("RopeLink");
            go.SetActive(false);
            var rope = go.AddComponent<RopeLink>();
            rope.a = MakeEnd(first);
            rope.b = MakeEnd(second);
            rope.balance = balance;
            go.SetActive(true); // Awake/OnEnable sau khi đủ dữ liệu: API ngoài dùng được ngay sau Create
            return rope;
        }

        private static End MakeEnd(PlayerHandle handle)
        {
            var go = handle.Life.gameObject;
            return new End
            {
                Handle = handle,
                Body = go.GetComponent<Rigidbody2D>(),
                Collider = go.GetComponent<Collider2D>(),
                Ground = go.GetComponent<PlayerGroundSensor>(),
                BaseMass = go.GetComponent<Rigidbody2D>().mass,
            };
        }

        private void OnEnable()
        {
            if (a == null || b == null) return;
            // Hai người xuyên nhau (Q16) – không dùng ma trận layer để không đụng Solo.
            if (a.Collider != null && b.Collider != null) Physics2D.IgnoreCollision(a.Collider, b.Collider, true);

            joint = a.Body.gameObject.AddComponent<DistanceJoint2D>();
            joint.connectedBody = b.Body;
            joint.autoConfigureConnectedAnchor = false;
            joint.autoConfigureDistance = false;
            joint.maxDistanceOnly = true;
            joint.enableCollision = false;
            joint.anchor = a.Collider != null ? a.Collider.offset : Vector2.zero;
            joint.connectedAnchor = b.Collider != null ? b.Collider.offset : Vector2.zero;
            length = MaxLength;
            joint.distance = length;
            Distance = Vector2.Distance(a.Anchor, b.Anchor);
            Active = true;
        }

        private void OnDisable() => Teardown();
        private void OnDestroy() => Teardown();

        private void Teardown()
        {
            if (a == null || b == null) return;
            if (joint != null) Destroy(joint);
            joint = null;
            if (a.Body != null) Restore(a);
            if (b.Body != null) Restore(b);
            pinned = null;
            if (a.Collider != null && b.Collider != null) Physics2D.IgnoreCollision(a.Collider, b.Collider, false);
            Active = false;
        }

        private void FixedUpdate()
        {
            if (a == null || b == null || a.Body == null || b.Body == null || balance == null) return;
            var dt = Time.fixedDeltaTime;

            Active = a.Alive && b.Alive;
            if (joint != null) joint.enabled = Active;
            if (!Active)
            {
                IsReeling = false;
                reelLatched = false;
                hangSeconds = 0f;
                Pin(null);
                Restore(a);
                Restore(b);
                return;
            }

            var max = MaxLength;
            var slack = SlackLength;
            var delta = b.Anchor - a.Anchor;
            Distance = delta.magnitude;
            var dir = Distance > 0.0001f ? delta / Distance : Vector2.up;

            var anchorA = AnchorIsA;
            var anchorB = AnchorIsB;
            a.Body.mass = RopeRules.EffectiveMass(a.BaseMass, anchorA, balance.coopRopeAnchorMassRatio);
            b.Body.mass = RopeRules.EffectiveMass(b.BaseMass, anchorB, balance.coopRopeAnchorMassRatio);

            var slackNow = Mathf.Min(slack, length);
            Tension = RopeRules.TensionAt(Distance, slackNow);
            var anchor = anchorA ? a : anchorB ? b : null;
            var hang = anchorA ? b : anchorB ? a : null;
            // "Treo" = neo đứng đất + người kia không đứng đất VÀ ở dưới neo. Người kia bay ngang/lên (bị phóng, quăng) thì không cuộn, không ghim neo.
            var hanging = anchor != null && hang.Anchor.y < anchor.Anchor.y;
            var taut = Tension == RopeTension.Taut;
            hangSeconds = hanging && taut ? hangSeconds + dt : 0f;
            // Cuộn có chốt: bắt đầu khi treo đủ lâu, tiếp tục (dù dây đã rút ngắn nên không còn "căng") tới khi người treo đáp đất / hết treo.
            reelLatched = hanging && (reelLatched || RopeRules.ShouldReel(true, false, Tension, hangSeconds, balance.coopRopeReelDelay));
            IsReeling = reelLatched;
            Pin(hanging ? anchor : null);

            if (IsReeling)
            {
                length = Mathf.Min(length, Distance);
                length = RopeRules.ReelLength(length, balance.coopRopeReelSpeed, dt, MinJointDistance);
                var toAnchor = anchor.Anchor - hang.Anchor;
                hang.Body.velocity = toAnchor.sqrMagnitude > 0.0001f ? toAnchor.normalized * balance.coopRopeReelSpeed : Vector2.zero;
            }
            else
            {
                length = max;
                ApplySpring(dir, slackNow, anchorA && hanging, anchorB && hanging);
            }
            joint.distance = Mathf.Max(MinJointDistance, length);
        }

        private void ApplySpring(Vector2 dirAtoB, float slackNow, bool anchorA, bool anchorB)
        {
            var separationSpeed = Vector2.Dot(b.Body.velocity - a.Body.velocity, dirAtoB);
            var force = RopeRules.SpringForce(Distance, slackNow, balance.coopRopeSpringStiffness, balance.coopRopeSpringDamping, separationSpeed);
            if (force <= 0f) return;
            if (!anchorA) a.Body.AddForce(dirAtoB * force);
            if (!anchorB) b.Body.AddForce(-dirAtoB * force);
        }

        /// <summary>
        /// Ghim người neo tại chỗ khi bạn treo dưới: vật liệu ma sát 0 + joint sẽ kéo tuột/lún xuống platform một chiều nếu không ghim.
        /// Ghim bằng cách đặt lại vị trí + vận tốc mỗi tick (KHÔNG dùng constraint: Rigidbody2D đóng băng sẽ nuốt vận tốc phóng).
        /// </summary>
        private void Pin(End anchor)
        {
            if (pinned != anchor)
            {
                pinned = anchor;
                pinnedPosition = anchor != null ? anchor.Body.position : Vector2.zero;
            }
            if (anchor == null) return;
            anchor.Body.position = pinnedPosition;
            anchor.Body.velocity = Vector2.zero;
        }

        private static void Restore(End end)
        {
            end.Body.mass = end.BaseMass;
        }
    }
}
