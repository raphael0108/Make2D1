using System;

namespace Poinpy.Core
{
    /// <summary>
    /// Số liệu một boss (GDD §10 #45, #46). Nằm trong <c>GameBalance.bosses[]</c> theo <see cref="bossId"/>
    /// để chỉnh một chỗ; hành vi boss đọc từ đây, không hard-code.
    /// </summary>
    [Serializable]
    public class BossBalance
    {
        public string bossId;
        [UnityEngine.Tooltip("Cảnh báo trước khi gây sát thương (giây) – #46: ~1.")]
        public float telegraphSeconds = 1f;
        [UnityEngine.Tooltip("Nghỉ giữa hai skill (giây).")]
        public float skillCooldownSeconds = 2.5f;
        [UnityEngine.Tooltip("Thời gian đòn đánh thật (Attack) sau Telegraph (giây).")]
        public float attackSeconds = 1f;
        [UnityEngine.Tooltip("Thời gian hồi sức sau mỗi đòn: điểm yếu dẫm được, boss phát sáng (giây) – #45: ~2.")]
        public float vulnerableSeconds = 2f;
        [UnityEngine.Tooltip("Bất tử ngắn sau mỗi lần bị dẫm (giây).")]
        public float hitInvulnerableSeconds = 1f;
        public float projectileSpeed = 5f;
        public int projectileCount = 5;
        [UnityEngine.Tooltip("Số cột lửa / thiên thạch mỗi đợt.")]
        public int columnCount = 3;
        [UnityEngine.Tooltip("Số slime con King_Slime đẻ ra mỗi lần.")]
        public int minionCount = 2;
        [UnityEngine.Tooltip("Tốc độ lan của sóng dậm (u/s).")]
        public float shockwaveSpeed = 6f;

        public BossBalance(string bossId)
        {
            this.bossId = bossId;
        }
    }
}
