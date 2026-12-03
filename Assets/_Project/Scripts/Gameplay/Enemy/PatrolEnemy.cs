using System.Collections;
using System.Linq;
using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Quái đi tuần (Slime): đi thẳng, quay đầu khi sắp rơi khỏi mép hoặc gặp tường. Bị đáp từ trên thì
    /// <see cref="Kill"/>: tắt va chạm, Hurt → Die rồi huỷ.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PatrolEnemy : MonoBehaviour
    {
        private const float DefaultClipSeconds = 0.3f;

        private static readonly int Move = Animator.StringToHash("Move");
        private static readonly int Hurt = Animator.StringToHash("Hurt");
        private static readonly int Die = Animator.StringToHash("Die");

        [SerializeField] private LayerMask groundMask;
        [SerializeField] private Collider2D bodyCollider;
        [SerializeField] private Animator animator;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private bool spriteFacesRight = true;
        [Tooltip("Tia kiểm tra mép: xuống dưới từ chân, cách thân khoảng này phía trước.")]
        [SerializeField] private float edgeCheckAhead = 0.15f;
        [SerializeField] private float edgeCheckDepth = 0.6f;
        [SerializeField] private float wallCheckDistance = 0.1f;
        [SerializeField] private float turnCooldown = 0.3f;

        private Rigidbody2D rb;
        private float speed = 1f;
        private int direction = -1;
        private float nextTurnTime;

        public bool IsDead { get; private set; }

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.freezeRotation = true;
            if (bodyCollider == null) bodyCollider = GetComponent<Collider2D>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        private void Start()
        {
            var balance = GameContext.Balance;
            if (balance != null) speed = balance.slimeMoveSpeed;
            if (animator != null) animator.Play(Move, 0, Random.value);
            ApplyFacing();
        }

        private void FixedUpdate()
        {
            if (IsDead) return;

            if (Time.time >= nextTurnTime && (AtEdge() || HitsWall()))
            {
                direction = -direction;
                nextTurnTime = Time.time + turnCooldown;
                ApplyFacing();
            }

            var v = rb.velocity;
            v.x = direction * speed;
            rb.velocity = v;
        }

        private bool AtEdge()
        {
            var b = bodyCollider.bounds;
            var origin = new Vector2(b.center.x + direction * (b.extents.x + edgeCheckAhead), b.min.y + 0.1f);
            return !Physics2D.Raycast(origin, Vector2.down, edgeCheckDepth, groundMask);
        }

        private bool HitsWall()
        {
            var b = bodyCollider.bounds;
            return Physics2D.Raycast(b.center, Vector2.right * direction, b.extents.x + wallCheckDistance, groundMask);
        }

        private void ApplyFacing()
        {
            if (spriteRenderer == null) return;
            spriteRenderer.flipX = spriteFacesRight ? direction < 0 : direction > 0;
        }

        public void Kill()
        {
            if (IsDead) return;
            IsDead = true;
            if (bodyCollider != null) bodyCollider.enabled = false;
            rb.velocity = Vector2.zero;
            rb.simulated = false;
            StartCoroutine(DeathRoutine());
        }

        private IEnumerator DeathRoutine()
        {
            if (animator == null)
            {
                Destroy(gameObject);
                yield break;
            }

            animator.Play(Hurt, 0, 0f);
            yield return new WaitForSeconds(ClipLength("_Hurt"));
            animator.Play(Die, 0, 0f);
            yield return new WaitForSeconds(ClipLength("_Die"));
            Destroy(gameObject);
        }

        private float ClipLength(string nameFragment)
        {
            var controller = animator.runtimeAnimatorController;
            if (controller == null) return DefaultClipSeconds;
            var clip = controller.animationClips.FirstOrDefault(c => c != null && c.name.Contains(nameFragment));
            return clip != null ? clip.length : DefaultClipSeconds;
        }
    }
}
