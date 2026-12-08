using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Quái đứng yên (Flower, Khu Vườn – Q13): không đi, không bay, đứng nguyên chỗ spawn trên platform và chạy Idle.
    /// Kinematic nên player không đẩy lệch được; vẫn dẫm từ trên để diệt (<see cref="PlayerStomp"/>), chạm cạnh/dưới = chết.
    /// Sinh map giữ thêm chỗ đáp cho đoạn platform có quái này (<c>stationaryExtraLandingCells</c>).
    /// </summary>
    public class StationaryEnemy : EnemyBase
    {
        private static readonly int Idle = Animator.StringToHash("Idle");

        public override EnemyBehavior Behavior => EnemyBehavior.Stationary;

        protected override void Awake()
        {
            base.Awake();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.freezeRotation = true;
        }

        private void Start()
        {
            if (animator != null) animator.Play(Idle, 0, Random.value); // lệch pha: nhiều Flower không nhún đồng bộ
        }
    }
}
