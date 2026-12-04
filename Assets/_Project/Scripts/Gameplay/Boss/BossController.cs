using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Boss (King_Slime ở Phiên 4a): kinematic, neo ở mép trên khung camera, đổi bên mỗi chu kỳ.
    /// Chu kỳ do <see cref="BossBrain"/>: Idle → Telegraph (~1s, vẽ cảnh báo) → Attack → Recover (phát sáng, điểm yếu dẫm được).
    /// Dẫm điểm yếu lúc lộ: <see cref="Hit"/>; đủ số lần = hạ boss. Mọi số liệu từ <see cref="BossBalance"/>.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [DefaultExecutionOrder(500)]
    public class BossController : MonoBehaviour
    {
        private const float DefaultClipSeconds = 0.4f;
        private const float StripHeight = 1.2f;
        private const float StripLockProgress = 0.5f;
        private const int MinionCap = 4;
        private const float MinionReapBelowCamera = 3f;

        private static readonly int IdleState = Animator.StringToHash("Idle");
        private static readonly int MoveState = Animator.StringToHash("Move");
        private static readonly int TelegraphState = Animator.StringToHash("Telegraph");
        private static readonly int AttackState = Animator.StringToHash("Attack");
        private static readonly int HurtState = Animator.StringToHash("Hurt");
        private static readonly int DieState = Animator.StringToHash("Die");

        [SerializeField] private Animator animator;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Collider2D[] colliders;
        [SerializeField] private bool spriteFacesRight = true;
        [Tooltip("Nửa kích thước thân (u) – builder ghi từ collider; Collider2D.bounds chưa đáng tin ngay sau Instantiate.")]
        [SerializeField] private Vector2 bodyExtents = new Vector2(1.5f, 1.2f);
        [Tooltip("Khoảng cách từ mép trên camera tới đỉnh boss (u).")]
        [SerializeField] private float topMargin = 0.4f;
        [SerializeField] private float sideMargin = 0.3f;
        [SerializeField] private float moveSpeed = 4f;

        private readonly List<GameObject> minions = new List<GameObject>();
        private readonly List<GameObject> warnings = new List<GameObject>();
        private readonly List<BossShockwave> waves = new List<BossShockwave>();

        private Rigidbody2D rb;
        private BossDefinition definition;
        private BossBalance data;
        private PlayerLife life;
        private Collider2D playerCollider;
        private Camera cam;
        private bool initialized;
        private bool isMoving;
        private int side = 1;
        private float targetX;
        private float lockedY;
        private bool stripLocked;
        private SpriteRenderer slamStrip;
        private int currentState = -1;
        private float animLockUntil;
        private Vector2 extents;

        public BossBrain Brain { get; private set; }
        public BossHealth Health { get; private set; }
        public bool IsDefeated { get; private set; }
        public bool IsVulnerable => initialized && !IsDefeated && Brain.IsVulnerable;
        public bool IsHitInvulnerable => initialized && Health.IsInvulnerable(Time.time);
        public int Minions => minions.Count(m => m != null);

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (colliders == null || colliders.Length == 0) colliders = GetComponentsInChildren<Collider2D>();
        }

        /// <summary>Gọi ngay sau Instantiate (cùng frame, trước Update đầu).</summary>
        public void Initialize(BossDefinition boss, BossBalance balance, int hitsRequired, PlayerLife player, Camera camera)
        {
            definition = boss;
            data = balance;
            life = player;
            playerCollider = player != null ? player.GetComponent<Collider2D>() : null;
            cam = camera;
            Health = new BossHealth(hitsRequired, balance.hitInvulnerableSeconds);
            Brain = new BossBrain(new BossTimings(balance.skillCooldownSeconds, balance.telegraphSeconds,
                balance.attackSeconds, balance.vulnerableSeconds), boss.skills);
            Brain.PhaseChanged += OnPhaseChanged;

            extents = bodyExtents;

            initialized = true;
            side = 1;
            targetX = AnchorX();
            ApplyPosition(new Vector2(targetX, AnchorY()));
            Face();
            PlayLoop(IdleState);
        }

        private void OnEnable() => GameEvents.PlayerRespawned += OnPlayerRespawned;

        private void OnDisable()
        {
            GameEvents.PlayerRespawned -= OnPlayerRespawned;
            if (Brain != null) Brain.PhaseChanged -= OnPhaseChanged;
        }

        // ---------- Vòng đời ----------

        private void Update()
        {
            if (!initialized || IsDefeated || life == null || life.IsDead) return;

            Brain.Tick(Time.deltaTime);
            UpdateWarnings();
            UpdateTint();
            UpdateAnimation();
            ReapMinions();
        }

        private void LateUpdate()
        {
            if (!initialized || IsDefeated) return;
            var current = (Vector2)transform.position;
            isMoving = !Mathf.Approximately(current.x, targetX);
            var x = Mathf.MoveTowards(current.x, targetX, moveSpeed * Time.deltaTime);
            ApplyPosition(new Vector2(x, AnchorY()));
        }

        private void OnPlayerRespawned()
        {
            if (!initialized || IsDefeated) return;
            Brain.ResetCycle();
            ClearAttacks();
            PlayLoop(IdleState);
        }

        // ---------- Vị trí ----------

        private float AnchorY() => cam.transform.position.y + cam.orthographicSize - extents.y - topMargin;

        private float AnchorX()
        {
            var halfWidth = cam.orthographicSize * cam.aspect;
            return cam.transform.position.x + side * Mathf.Max(0f, halfWidth - extents.x - sideMargin);
        }

        private void ApplyPosition(Vector2 position)
        {
            transform.position = new Vector3(position.x, position.y, 0f);
            rb.position = position;
        }

        private void Face()
        {
            if (spriteRenderer == null) return;
            // Boss ở bên phải nhìn sang trái và ngược lại.
            var lookDirection = -side;
            spriteRenderer.flipX = spriteFacesRight ? lookDirection < 0 : lookDirection > 0;
        }

        // ---------- Pha ----------

        private void OnPhaseChanged(BossPhase phase, BossSkillKind skill)
        {
            switch (phase)
            {
                case BossPhase.Idle:
                    side = -side;
                    targetX = AnchorX();
                    Face();
                    break;
                case BossPhase.Telegraph:
                    BeginTelegraph(skill);
                    PlayLoop(TelegraphState);
                    break;
                case BossPhase.Attack:
                    ClearWarnings();
                    Attack(skill);
                    PlayLoop(AttackState);
                    break;
                case BossPhase.Recover:
                    PlayLoop(IdleState);
                    break;
            }
        }

        private void BeginTelegraph(BossSkillKind skill)
        {
            ClearWarnings();
            switch (skill)
            {
                case BossSkillKind.JumpSlamShockwave:
                    stripLocked = false;
                    slamStrip = BossWarning.CreateBlock("SlamWarning", transform.parent, new Color(1f, 0.2f, 0.15f, 0.3f), 18);
                    warnings.Add(slamStrip.gameObject);
                    UpdateSlamStrip();
                    break;
                case BossSkillKind.SpawnMinions:
                    foreach (var spawn in MinionSpawnPoints())
                    {
                        var marker = BossWarning.CreateBlock("MinionWarning", transform.parent, new Color(1f, 0.85f, 0.2f, 0.5f), 18);
                        marker.transform.localScale = new Vector3(0.7f, 0.7f, 1f);
                        marker.transform.position = spawn;
                        warnings.Add(marker.gameObject);
                    }
                    break;
                default:
                    Debug.LogWarning($"[BossController] Skill {skill} chưa hỗ trợ (Phiên 4b) – bỏ qua.");
                    break;
            }
        }

        private void Attack(BossSkillKind skill)
        {
            switch (skill)
            {
                case BossSkillKind.JumpSlamShockwave:
                    SpawnShockwave();
                    break;
                case BossSkillKind.SpawnMinions:
                    SpawnMinions();
                    break;
            }
        }

        // ---------- JumpSlamShockwave ----------

        private float PlayerBandY() => playerCollider != null ? playerCollider.bounds.center.y : life.transform.position.y;

        private float EdgeX(int direction) => cam.transform.position.x + direction * (cam.orthographicSize * cam.aspect + 1f);

        private void UpdateSlamStrip()
        {
            if (slamStrip == null) return;
            if (!stripLocked)
            {
                lockedY = PlayerBandY();
                if (Brain.PhaseProgress >= StripLockProgress) stripLocked = true;
            }
            var from = transform.position.x;
            var to = EdgeX(-side);
            slamStrip.transform.position = new Vector3((from + to) * 0.5f, lockedY, 0f);
            slamStrip.transform.localScale = new Vector3(Mathf.Abs(to - from), StripHeight, 1f);
            var c = slamStrip.color;
            c.a = stripLocked ? BossWarning.BlinkAlpha(Time.time, Brain.PhaseProgress, 0.45f, 0.8f)
                              : BossWarning.BlinkAlpha(Time.time, Brain.PhaseProgress, 0.2f, 0.4f);
            slamStrip.color = c;
        }

        private void SpawnShockwave()
        {
            waves.RemoveAll(w => w == null);
            waves.Add(BossShockwave.Spawn(transform.parent, transform.position.x, EdgeX(-side), lockedY, StripHeight,
                data.shockwaveSpeed, life, new Color(1f, 0.45f, 0.2f, 0.95f)));
        }

        // ---------- SpawnMinions ----------

        private IEnumerable<Vector3> MinionSpawnPoints()
        {
            var count = Mathf.Max(0, Mathf.Min(data.minionCount, MinionCap - Minions));
            var y = transform.position.y - extents.y - 0.4f;
            for (var i = 0; i < count; i++)
                yield return new Vector3(transform.position.x - side * (extents.x + 0.6f + 1.2f * i), y, 0f);
        }

        private void SpawnMinions()
        {
            if (definition.minionPrefab == null) return;
            foreach (var point in MinionSpawnPoints().ToList())
            {
                var minion = Instantiate(definition.minionPrefab, point, Quaternion.identity, transform.parent);
                foreach (var mc in minion.GetComponentsInChildren<Collider2D>())
                    foreach (var bc in colliders)
                        if (bc != null) Physics2D.IgnoreCollision(mc, bc);
                minions.Add(minion);
            }
        }

        private void ReapMinions()
        {
            var bottom = cam.transform.position.y - cam.orthographicSize - MinionReapBelowCamera;
            for (var i = minions.Count - 1; i >= 0; i--)
            {
                var m = minions[i];
                if (m == null) { minions.RemoveAt(i); continue; }
                if (m.transform.position.y >= bottom) continue;
                Destroy(m);
                minions.RemoveAt(i);
            }
        }

        // ---------- Cảnh báo / dọn ----------

        private void UpdateWarnings()
        {
            if (Brain.Phase != BossPhase.Telegraph) return;
            UpdateSlamStrip();
            foreach (var w in warnings)
            {
                if (w == null || (slamStrip != null && w == slamStrip.gameObject)) continue;
                var sr = w.GetComponent<SpriteRenderer>();
                var c = sr.color;
                c.a = BossWarning.BlinkAlpha(Time.time, Brain.PhaseProgress, 0.3f, 0.9f);
                sr.color = c;
            }
        }

        private void ClearWarnings()
        {
            foreach (var w in warnings) if (w != null) Destroy(w);
            warnings.Clear();
            slamStrip = null;
        }

        private void ClearAttacks()
        {
            ClearWarnings();
            foreach (var w in waves) if (w != null) Destroy(w.gameObject);
            waves.Clear();
            foreach (var m in minions) if (m != null) Destroy(m);
            minions.Clear();
        }

        // ---------- Hiển thị ----------

        private void UpdateTint()
        {
            if (spriteRenderer == null) return;
            var color = Color.white;
            if (Brain.Phase == BossPhase.Recover)
                color = Color.Lerp(Color.white, new Color(1f, 0.95f, 0.35f), 0.5f + 0.5f * Mathf.Sin(Time.time * 12f));
            else if (Brain.Phase == BossPhase.Telegraph)
                color = Color.Lerp(Color.white, new Color(1f, 0.45f, 0.4f), BossWarning.BlinkAlpha(Time.time, Brain.PhaseProgress, 0f, 0.8f));
            spriteRenderer.color = color;
        }

        private void UpdateAnimation()
        {
            if (Time.time < animLockUntil || animator == null) return;
            if (Brain.Phase == BossPhase.Idle) PlayLoop(isMoving ? MoveState : IdleState);
            else if (Brain.Phase == BossPhase.Recover) PlayLoop(IdleState);
        }

        private void PlayLoop(int state)
        {
            if (animator == null || state == currentState) return;
            currentState = state;
            animator.Play(state, 0, 0f);
        }

        private void PlayOnce(int state, string clipFragment)
        {
            if (animator == null) return;
            currentState = state;
            animator.Play(state, 0, 0f);
            animLockUntil = Time.time + ClipLength(clipFragment);
        }

        private float ClipLength(string fragment)
        {
            if (animator == null || animator.runtimeAnimatorController == null) return DefaultClipSeconds;
            var clip = animator.runtimeAnimatorController.animationClips.FirstOrDefault(c => c != null && c.name.Contains(fragment));
            return clip != null ? clip.length : DefaultClipSeconds;
        }

        // ---------- Bị dẫm ----------

        /// <summary>Dẫm điểm yếu. <see cref="PlayerStomp"/> chỉ gọi khi <see cref="IsVulnerable"/>.</summary>
        /// <returns>true nếu cú dẫm được tính.</returns>
        public bool Hit()
        {
            if (!initialized || IsDefeated || !Health.TryHit(Time.time)) return false;
            Brain.EndRecoverEarly();
            ClearAttacks();
            if (spriteRenderer != null) spriteRenderer.color = Color.white;
            GameEvents.RaiseBossHit(Health.Remaining);
            if (Health.IsDefeated) Defeat();
            else PlayOnce(HurtState, "_Hurt");
            return true;
        }

        private void Defeat()
        {
            IsDefeated = true;
            ClearAttacks();
            foreach (var c in colliders) if (c != null) c.enabled = false;
            GameEvents.RaiseBossDefeated(transform.position);
            StartCoroutine(DieRoutine());
        }

        private IEnumerator DieRoutine()
        {
            PlayOnce(DieState, "_Die");
            yield return new WaitForSeconds(ClipLength("_Die") + 0.3f);
            Destroy(gameObject);
        }
    }
}
