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
        [UnityEngine.Tooltip("Cảnh báo trước khi gây sát thương (giây) – #46: ≥1 (test tay boss: 1.4).")]
        public float telegraphSeconds = 1.4f;
        [UnityEngine.Tooltip("Nghỉ giữa hai skill (giây).")]
        public float skillCooldownSeconds = 3.5f;
        [UnityEngine.Tooltip("Thời gian đòn đánh thật (Attack) sau Telegraph (giây).")]
        public float attackSeconds = 1f;
        public float projectileSpeed = 5f;
        public int projectileCount = 5;
        [UnityEngine.Tooltip("Số cột lửa / thiên thạch mỗi đợt.")]
        public int columnCount = 3;
        [UnityEngine.Tooltip("Số slime con King_Slime đẻ ra mỗi lần.")]
        public int minionCount = 2;
        [UnityEngine.Tooltip("Tốc độ lan của sóng dậm (u/s).")]
        public float shockwaveSpeed = 6f;
        [UnityEngine.Tooltip("Số dải sóng dậm mỗi lần ở đầu ải (tăng nhẹ theo độ cao, xem GameBalance.bossIntensityBonus).")]
        public int shockwaveCount = 1;

        public BossBalance(string bossId)
        {
            this.bossId = bossId;
        }
    }
}
