using Poinpy.Gameplay;
using UnityEngine;

namespace Poinpy.Run
{
    /// <summary>
    /// Một biome (GDD §3): tileset, nền, Portal, quái/bẫy theo biome, boss. Chỉ dữ liệu hiển thị/danh sách;
    /// mọi số liệu cân bằng nằm trong <c>GameBalance</c>.
    /// </summary>
    [CreateAssetMenu(menuName = "Poinpy/Biome Config", fileName = "Biome_")]
    public class BiomeConfig : ScriptableObject
    {
        public string biomeId;
        [Tooltip("Key localization tên biome (strings.csv).")]
        public string nameKey;
        public Color skyColor = Color.white;
        public TileTheme tiles = new TileTheme();

        [Header("Nền parallax")]
        public Sprite[] parallaxFar;
        public Sprite[] parallaxNear;
        public Color parallaxFarTint = new Color(1f, 1f, 1f, 0.55f);
        public Color parallaxNearTint = new Color(1f, 1f, 1f, 0.8f);

        [Header("Portal")]
        public Sprite portalIdle;
        public Sprite portalActive;
        [Tooltip("Portal ải Boss.")]
        public Sprite portalBoss;

        [Header("Nội dung theo biome")]
        public GameObject[] enemyPrefabs;
        [Tooltip("Bẫy tĩnh (Phiên 3, art UNSURE – GDD #47).")]
        public GameObject[] staticHazardPrefabs;
        [Tooltip("Chướng ngại di động (Phiên 3).")]
        public GameObject[] movingHazardPrefabs;
        public BossDefinition boss;
    }
}
