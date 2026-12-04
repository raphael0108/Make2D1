using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>Đánh dấu collider đầu boss: dẫm từ trên khi <see cref="BossController.IsVulnerable"/> mới tính (xem <see cref="PlayerStomp"/>).</summary>
    public class BossWeakPoint : MonoBehaviour
    {
        public BossController Boss => GetComponentInParent<BossController>();
    }
}
