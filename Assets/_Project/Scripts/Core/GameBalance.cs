using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace Poinpy.Core
{
    /// <summary>
    /// Mọi hằng số gameplay/kinh tế (GDD_v2 §11, gồm các quyết định §10 #1–#30).
    /// Giá trị khởi tạo dưới đây là giá trị "khởi đầu" của GDD; chỉnh trên asset
    /// <c>Assets/_Project/Data/GameBalance.asset</c>, không hard-code ở nơi khác.
    /// </summary>
    [CreateAssetMenu(menuName = "Poinpy/Game Balance", fileName = "GameBalance")]
    public class GameBalance : ScriptableObject
    {
        public const string AssetPath = "Assets/_Project/Data/GameBalance.asset";

        [Header("Phóng (§2, #13, #15, #39)")]
        [Tooltip("Tổng số lần phóng tối đa, GỒM cả cú phóng từ mặt đất (#39). Skin Legendary +extraLaunches.")]
        [FormerlySerializedAs("maxAirLaunches")]
        public int maxLaunches = 2;
        [Tooltip("Độ cao đỉnh (units) khi phóng thẳng đứng với độ kéo tối đa (kéo hết tầm). Vận tốc v = sqrt(2·g·h), g = |Physics2D.gravity.y| × playerGravityScale. Dùng cho cả phóng trên không (GDD §10 #31).")]
        public float maxLaunchHeight = 7f;
        [Tooltip("Độ cao đỉnh (units) khi phóng thẳng đứng với độ kéo nhỏ nhất còn hợp lệ (= minDragDistance).")]
        public float minLaunchHeight = 1.5f;
        [Tooltip("Khoảng kéo tối đa, units (khởi đầu từ code cũ). Kéo từ minDragDistance → maxDragDistance nội suy tuyến tính minLaunchHeight → maxLaunchHeight.")]
        public float maxDragDistance = 3f;
        [Tooltip("Time.timeScale khi đang ngắm (khởi đầu từ code cũ).")]
        public float aimSlowMoScale = 0.2f;
        [Tooltip("Dẫm đầu quái hồi bao nhiêu lần phóng, không vượt tối đa; không reset combo (#34). Ăn quả KHÔNG hồi lượt.")]
        public int launchRefillOnKill = 1;
        [Tooltip("Đáp đất/platform chỉ tính khi pháp tuyến tiếp xúc normal.y ≥ ngưỡng này và vận tốc dọc ≤ 0 (#34).")]
        public float landingNormalThreshold = 0.5f;
        [Tooltip("Đáp chỉ tính khi player đang rơi: vận tốc dọc ≤ giá trị này (u/s; dương nhỏ để bù sai số solver khi đứng yên) (#36).")]
        public float landingMaxVerticalSpeed = 0.05f;
        [Tooltip("Đáy collider player phải ≥ mặt tiếp xúc − sai số này (units); chặn tính là đáp khi đang ở giữa thân platform lúc bay xuyên (#36).")]
        public float landingSurfaceTolerance = 0.05f;
        [Tooltip("Nảy tường: vận tốc ngang mới = −vận tốc ngang cũ × hệ số này; vận tốc dọc giữ nguyên (#33).")]
        public float wallBounceFactor = 0.6f;
        [Tooltip("Pháp tuyến va chạm y > ngưỡng = đáp từ trên → quái chết (#15).")]
        public float stompNormalThreshold = 0.5f;
        [Tooltip("Vận tốc nảy lên sau khi diệt quái (khởi đầu từ code cũ).")]
        public float stompBounceVelocity = 6f;
        [Tooltip("Phóng từ mặt đất có trừ 1 lượt không? true = mọi cú phóng đều tốn lượt, tổng = maxLaunches (GDD §10 #39, thay #32).")]
        public bool groundLaunchConsumesCharge = true;
        [Tooltip("Kéo ngắn hơn khoảng này (units) khi thả = không phóng; nếu thả nhanh thì là Dậm xuống (#40). Khởi đầu – Claude đặt.")]
        public float minDragDistance = 0.3f;

        [Header("Dậm xuống (#40)")]
        [Tooltip("Chạm rồi thả trong ≤ N giây (thời gian thật) với độ kéo < minDragDistance = Dậm xuống.")]
        public float tapMaxDuration = 0.2f;
        [Tooltip("Vận tốc rơi khi dậm (u/s), giữ cố định tới khi chạm đất/quái (khởi đầu từ slamForce code cũ).")]
        public float diveSpeed = 25f;

        [Header("Vật lý Player (khởi đầu từ prefab Player_P1 cũ)")]
        public float playerGravityScale = 1f;
        public float playerMass = 1f;

        [Header("Đường ngắm (khởi đầu từ code cũ)")]
        public int trajectoryPoints = 15;
        [Tooltip("Bước thời gian giữa 2 điểm đường ngắm, giây mô phỏng.")]
        public float trajectoryTimeStep = 0.05f;

        [Header("Đặt item (#37)")]
        [Tooltip("Quả / Fruit Coin phải cách ô Ground (và Wall) ít nhất N ô theo cả chiều ngang lẫn dọc.")]
        public int itemClearance = 1;

        [Header("Quái / Camera (khởi đầu – Claude đặt)")]
        [Tooltip("Tốc độ đi tuần của Slime, units/s.")]
        public float slimeMoveSpeed = 1f;
        [Tooltip("Orthographic size camera Hub (nửa chiều cao màn hình, units). Camera ải Solo tính tự động từ levelWidth.")]
        public float cameraOrthoSize = 9f;
        [Tooltip("Bề rộng màn chơi Solo tính cả 2 tường (units). Phải khớp builder Game Scene (tường x −6..6 = 12).")]
        public float levelWidth = 12f;
        [Tooltip("Lề thêm tổng cộng vào bề rộng nhìn thấy (units). Camera ải Solo: orthographicSize = ((levelWidth + cameraWidthMargin) / 2) / aspect, aspect = width / height màn hình; X cố định giữa màn chơi, chỉ theo player theo Y.")]
        public float cameraWidthMargin = 0.4f;

        [Header("Combo (§4, #14)")]
        [Tooltip("Hệ số khi combo dưới comboStartLaunches (0–4 lần: ×1.0).")]
        public float comboBaseMultiplier = 1f;
        public int comboStartLaunches = 5;
        public float comboStartMultiplier = 1.5f;
        public int comboMaxLaunches = 10;
        public float comboMaxMultiplier = 2f;

        [Header("Điểm (§4, #16, #17, #20)")]
        public int fruitPoints = 10;
        public int enemyKillPoints = 25;
        public int bossKillPoints = 500;
        [Tooltip("Điểm boss có nhân combo (#20 – giả định của Claude).")]
        public bool bossKillAppliesCombo = true;
        [Tooltip("Fruit Coin nhặt được không cộng điểm (#16).")]
        public int fruitCoinPoints = 0;
        [Tooltip("Điểm / 1 unit độ cao cao nhất mới đạt, không nhân combo (#17).")]
        public float heightPointsPerUnit = 1f;

        [Header("Ải (§3, #18, #20, #24, #30)")]
        public int stagesPerRun = 4;
        [Tooltip("Độ cao tới Portal + tỷ lệ spawn % quả/quái/bẫy (khởi đầu từ LevelConfig cũ).")]
        public StageBalance[] stages =
        {
            new StageBalance(StageType.SpeedRush, 150f, 100f, 0f, 0f),
            new StageBalance(StageType.Survival, 250f, 10f, 50f, 40f),
            new StageBalance(StageType.Hybrid, 300f, 50f, 25f, 25f),
            new StageBalance(StageType.Boss, 150f, 40f, 30f, 30f),
        };
        [Tooltip("Khoảng cách dọc giữa các lần spawn, units (khởi đầu từ code cũ).")]
        public float spawnIntervalY = 5f;
        public float speedRushTimeLimit = 90f;
        [Tooltip("Hết giờ Speed Rush, xem quảng cáo = +N giây (#18).")]
        public float speedRushReviveBonusSeconds = 15f;
        public float checkpointSpacing = 50f;
        public int bossWeakPointHits = 3;

        [Header("Hồi sinh (§7, #10, #23)")]
        public float reviveCountdownSeconds = 5f;
        public float reviveInvulnerableSeconds = 2f;
        public int adRevivesPerStage = 1;
        [Tooltip("Độ mờ nền đen bảng hồi sinh, kẹp trong [Min, Max] (§7: 50–70%).")]
        [Range(0f, 1f)] public float reviveOverlayAlpha = 0.6f;
        [Range(0f, 1f)] public float reviveOverlayAlphaMin = 0.5f;
        [Range(0f, 1f)] public float reviveOverlayAlphaMax = 0.7f;
        [Tooltip("Khiên chặn được rơi vực? (#10 – giả định của Claude: không).")]
        public bool shieldBlocksFall = false;

        [Header("Kinh tế (§5, #21, #22, #29)")]
        public int pointsPerFruitCoin = 100;
        public float fullRunCoinMultiplier = 2f;
        public int badgesPerFullRun = 1;
        [Tooltip("Thua giữa chừng giữ bao nhiêu % coin đã nhặt (§5: 100%).")]
        public float lossCoinKeepRatio = 1f;

        [Header("Gacha (§6, #1, #2, #25, #26)")]
        public int singlePullCost = 500;
        public int tenPullCost = 4500;
        public int tenPullCount = 10;
        [Tooltip("Tỷ lệ % theo độ hiếm, tổng phải = 100.")]
        public RarityValues gachaRates = new RarityValues(70f, 20f, 9f, 1f);
        [Tooltip("Chắc chắn Legendary ở lượt thứ N kể từ Legendary gần nhất.")]
        public int pityPulls = 50;
        [Tooltip("Hoàn khi trùng skin, tính trên giá thực trả mỗi lượt (250 / 225).")]
        public float duplicateRefundRatio = 0.5f;

        [Header("Shop (§6, #8)")]
        public RarityValues shopPrices = new RarityValues(2000f, 4000f, 7000f, 10000f);

        [Header("Skin (§6, #10)")]
        public string defaultSkinId = "Classic_Cat";
        public SkinRarityBuff[] skinBuffs =
        {
            new SkinRarityBuff(Rarity.Common, 0f, 0f, 0, 0),
            new SkinRarityBuff(Rarity.Rare, 0.05f, 0f, 0, 0),
            new SkinRarityBuff(Rarity.Epic, 0.05f, 0.05f, 0, 0),
            new SkinRarityBuff(Rarity.Legendary, 0.10f, 0f, 1, 1),
        };
        public SkinRarityEntry[] skinRarities =
        {
            new SkinRarityEntry("Classic_Cat", Rarity.Common),
            new SkinRarityEntry("Panda_Poinpy", Rarity.Common),
            new SkinRarityEntry("Dino_Poinpy", Rarity.Common),
            new SkinRarityEntry("Sakura_Cat", Rarity.Rare),
            new SkinRarityEntry("Angel_Poinpy", Rarity.Rare),
            new SkinRarityEntry("Galaxy_Cat", Rarity.Epic),
            new SkinRarityEntry("Devil_Poinpy", Rarity.Epic),
            new SkinRarityEntry("Golden_King", Rarity.Legendary),
        };

        [Header("Buff roguelike (§7, #11, #30)")]
        [Tooltip("+% lực phóng mỗi lần chọn, cộng dồn.")]
        public float roguelikeLaunchForceBonus = 0.10f;
        [Tooltip("Bán kính trường hút trái cây, units.")]
        public float roguelikeFruitMagnetRadius = 2f;
        [Tooltip("+% phạm vi dây Co-op (tạm, chỉnh ở Phase 5).")]
        public float roguelikeRopeRangeBonus = 0.20f;
        [Tooltip("Số mạng dự phòng mỗi lần chọn buff (#11).")]
        public int roguelikeExtraLifeCount = 1;
        public int buffChoicesPerStage = 3;
        public bool roguelikeBuffsStack = true;

        [Header("Run / Biome (§3, #28)")]
        [Tooltip("Không chọn lại biome của run liền trước khi đã mở ≥ N biome.")]
        public int noRepeatBiomeMinUnlocked = 2;

        [Header("Co-op (§2, #3)")]
        public float teamRescueBonusPerSave = 0.1f;
        public float teamMultiplierCap = 1.5f;
        [Tooltip("Chỉ thua khi cả hai cùng rơi (mặc định ROADMAP Phase 5).")]
        public bool coopLoseOnlyWhenBothFall = true;

        public StageBalance GetStage(StageType type)
        {
            foreach (var stage in stages)
            {
                if (stage != null && stage.type == type) return stage;
            }
            throw new ArgumentException($"GameBalance thiếu cấu hình ải {type}", nameof(type));
        }

        /// <summary>Tổng lượt phóng tối đa cho skin độ hiếm <paramref name="rarity"/> (Legendary +1, #39).</summary>
        public int MaxLaunchesFor(Rarity rarity) => maxLaunches + GetSkinBuff(rarity).extraLaunches;

        public SkinRarityBuff GetSkinBuff(Rarity rarity)
        {
            foreach (var buff in skinBuffs)
            {
                if (buff != null && buff.rarity == rarity) return buff;
            }
            throw new ArgumentException($"GameBalance thiếu buff skin {rarity}", nameof(rarity));
        }

        public bool TryGetSkinRarity(string skinId, out Rarity rarity)
        {
            foreach (var entry in skinRarities)
            {
                if (entry != null && entry.skinId == skinId)
                {
                    rarity = entry.rarity;
                    return true;
                }
            }
            rarity = Rarity.Common;
            return false;
        }

        private void OnValidate()
        {
            if (gachaRates != null && Mathf.Abs(gachaRates.Sum - 100f) > 0.001f)
                Debug.LogWarning($"[GameBalance] Tổng tỷ lệ gacha = {gachaRates.Sum}, phải = 100.", this);

            if (stages == null) return;
            foreach (var stage in stages)
            {
                if (stage != null && Mathf.Abs(stage.RateSum - 100f) > 0.001f)
                    Debug.LogWarning($"[GameBalance] Tỷ lệ spawn ải {stage.type} = {stage.RateSum}, phải = 100.", this);
            }
        }
    }
}
