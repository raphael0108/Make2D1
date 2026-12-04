using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Định nghĩa một boss (GDD §10 #45, #46): id khớp <c>GameBalance.bosses[].bossId</c>, prefab (Phiên 4) và 2 skill.
    /// Số liệu (thời gian, tốc độ, số lượng) KHÔNG đặt ở đây mà ở <c>GameBalance</c>.
    /// </summary>
    [CreateAssetMenu(menuName = "Poinpy/Boss Definition", fileName = "Boss_")]
    public class BossDefinition : ScriptableObject
    {
        public string bossId;
        public string nameKey;
        [Tooltip("Prefab boss (gán ở Phiên 4).")]
        public GameObject prefab;
        [Tooltip("Prefab slime con (King_Slime – skill SpawnMinions).")]
        public GameObject minionPrefab;
        [Tooltip("Mỗi boss 2 skill, luân phiên.")]
        public BossSkillKind[] skills;
    }
}
