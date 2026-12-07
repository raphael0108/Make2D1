using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Nối sự kiện gameplay → hạt / rung màn hình / hit-stop (Phase 7e). Code gameplay không tự gọi juice (cùng ý với AudioEventBridge).
    /// Số liệu ở <see cref="FeelConfig"/>; mật độ hạt theo Chất lượng đồ hoạ (<see cref="VfxQuality"/>); rung theo công tắc Cài đặt.
    /// Hit-stop dẫm quái: chỉ lần dẫm đầu của chuỗi chưa chạm đất (<see cref="StompChain"/>, Q8); chết ~120ms.
    /// Tự tạo <see cref="VfxPool"/>, gắn <see cref="CameraShake"/> vào camera chính và <see cref="PlayerFeel"/> vào player (không cần sửa prefab).
    /// </summary>
    public class FeelDirector : MonoBehaviour
    {
        private const float MinImpactDustSpeed = 1.5f;
        private const float MaxDustSpeedFactor = 1.6f;
        private const float MinDustSpeedFactor = 0.6f;

        private readonly StompChain stompChain = new StompChain();
        private VfxPool pool;
        private Transform player;

        public StompChain Chain => stompChain;

        private void Awake()
        {
            var poolGo = new GameObject("VfxPool");
            poolGo.transform.SetParent(transform, false);
            pool = poolGo.AddComponent<VfxPool>();

            var cam = Camera.main;
            if (cam != null && cam.GetComponent<CameraShake>() == null) cam.gameObject.AddComponent<CameraShake>();

            var launcher = FindObjectOfType<PlayerLauncher>();
            if (launcher != null)
            {
                player = launcher.transform;
                if (launcher.GetComponent<PlayerFeel>() == null) launcher.gameObject.AddComponent<PlayerFeel>();
            }
        }

        private void OnEnable()
        {
            GameEvents.PlayerLaunched += OnLaunched;
            GameEvents.PlayerImpact += OnImpact;
            GameEvents.EnemyKilled += OnStomp;
            GameEvents.FruitCollected += OnFruit;
            GameEvents.CoinCollected += OnCoin;
            GameEvents.PlayerDied += OnDied;
            GameEvents.PlayerRespawned += OnRespawned;
            GameEvents.BossSkillFired += OnBossSkill;
            GameEvents.StageStarted += OnStageStarted;
        }

        private void OnDisable()
        {
            GameEvents.PlayerLaunched -= OnLaunched;
            GameEvents.PlayerImpact -= OnImpact;
            GameEvents.EnemyKilled -= OnStomp;
            GameEvents.FruitCollected -= OnFruit;
            GameEvents.CoinCollected -= OnCoin;
            GameEvents.PlayerDied -= OnDied;
            GameEvents.PlayerRespawned -= OnRespawned;
            GameEvents.BossSkillFired -= OnBossSkill;
            GameEvents.StageStarted -= OnStageStarted;
            TimeScaleService.ClearHitStop();
        }

        private static int Quality
        {
            get
            {
                var save = SaveSystem.Instance;
                return save != null && save.Data != null && save.Data.settings != null ? save.Data.settings.graphicsQuality : 1;
            }
        }

        private Vector3 PlayerFeetFallback => player != null ? player.position : Vector3.zero;

        // ---------- Người chơi ----------

        private void OnLaunched(bool fromGround)
        {
            var feel = FeelConfig.Current;
            var feet = PlayerFeetFallback;
            if (fromGround)
            {
                Dust(feet, VfxQuality.Count(feel.particlesLaunch, Quality), 1f);
                return;
            }

            var launcher = player != null ? player.GetComponent<PlayerLauncher>() : null;
            var v = launcher != null ? launcher.LastLaunchVelocity : Vector2.up;
            var center = feet + Vector3.up * 0.6f;
            pool.Emit(new VfxBurst
            {
                Position = center, Count = VfxQuality.Count(feel.particlesLaunch, Quality), Color = feel.dustColor, Shape = VfxShape.Dot,
                Speed = feel.particleSpeed, Lifetime = feel.particleLifetime, Size = feel.particleSize * 1.3f,
                AngleDegrees = Mathf.Atan2(-v.y, -v.x) * Mathf.Rad2Deg, SpreadDegrees = 60f, SpeedJitter = 0.35f,
            });
            if (VfxQuality.ExtrasEnabled(Quality)) pool.Ring(center, feel.dustColor, feel.ringRadiusStomp * 0.6f, feel.ringSeconds);
        }

        private void OnImpact(Vector3 feet, float fallSpeed, bool fromDive)
        {
            stompChain.Reset();
            var feel = FeelConfig.Current;
            if (fromDive)
            {
                Dust(feet, VfxQuality.Count(feel.particlesDive, Quality), 1.4f);
                if (VfxQuality.ExtrasEnabled(Quality)) pool.Ring(feet + Vector3.up * 0.1f, feel.dustColor, feel.ringRadiusDive, feel.ringSeconds);
                CameraShake.Add(feel.shakeDive);
                return;
            }

            if (fallSpeed < MinImpactDustSpeed) return; // chạm đất nhẹ/đứng yên: không bụi
            var scale = Mathf.Lerp(MinDustSpeedFactor, MaxDustSpeedFactor, Mathf.Clamp01(fallSpeed / feel.squashLandRefSpeed));
            Dust(feet, VfxQuality.Count(Mathf.RoundToInt(feel.particlesLand * scale), Quality), scale);
            if (fallSpeed >= feel.shakeHardLandSpeed) CameraShake.Add(feel.shakeHardLand);
        }

        /// <summary>Bụi bốc hai bên chân.</summary>
        private void Dust(Vector3 feet, int count, float strength)
        {
            if (count <= 0) return;
            var feel = FeelConfig.Current;
            var half = Mathf.Max(1, count / 2);
            for (var side = 0; side < 2; side++)
            {
                pool.Emit(new VfxBurst
                {
                    Position = feet + Vector3.up * 0.05f, Count = half, Color = feel.dustColor, Shape = VfxShape.Dot,
                    Speed = feel.particleSpeed * strength, Lifetime = feel.particleLifetime, Size = feel.particleSize * 1.4f,
                    AngleDegrees = side == 0 ? 165f : 15f, SpreadDegrees = 40f, Gravity = -1.5f, SpeedJitter = 0.4f, SpawnWidth = 0.25f,
                });
            }
        }

        // ---------- Quái / vật phẩm ----------

        private void OnStomp(Vector3 position)
        {
            var feel = FeelConfig.Current;
            pool.Emit(new VfxBurst
            {
                Position = position, Count = VfxQuality.Count(feel.particlesStomp, Quality), Color = feel.stompSmokeColor, Shape = VfxShape.Dot,
                Speed = feel.particleSpeed * 0.8f, Lifetime = feel.particleLifetime * 1.2f, Size = feel.particleSize * 2f,
                AngleDegrees = 90f, SpreadDegrees = 360f, Gravity = -1f, SpeedJitter = 0.4f,
            });
            if (VfxQuality.ExtrasEnabled(Quality))
            {
                pool.Emit(new VfxBurst
                {
                    Position = position, Count = 5, Color = feel.starColor, Shape = VfxShape.Star,
                    Speed = feel.particleSpeed * 1.2f, Lifetime = feel.particleLifetime, Size = feel.particleSize * 2.4f,
                    AngleDegrees = 90f, SpreadDegrees = 220f, Gravity = 4f, SpeedJitter = 0.3f,
                });
                pool.Ring(position, feel.starColor, feel.ringRadiusStomp, feel.ringSeconds);
            }
            CameraShake.Add(feel.shakeStomp);
            if (stompChain.RegisterStomp()) TimeScaleService.HitStop(feel.hitStopStompSeconds);
        }

        private void OnFruit(FruitType type, Vector3 position)
        {
            var feel = FeelConfig.Current;
            var color = FruitColors.For(type);
            pool.Emit(new VfxBurst
            {
                Position = position, Count = VfxQuality.Count(feel.particlesFruit, Quality), Color = color, Shape = VfxShape.Square,
                Speed = feel.particleSpeed, Lifetime = feel.particleLifetime, Size = feel.particleSize * 1.2f,
                AngleDegrees = 90f, SpreadDegrees = 360f, Gravity = 2f, SpeedJitter = 0.4f,
            });
            if (VfxQuality.ExtrasEnabled(Quality))
            {
                pool.Emit(new VfxBurst
                {
                    Position = position, Count = 3, Color = Color.Lerp(color, Color.white, 0.5f), Shape = VfxShape.Star,
                    Speed = feel.particleSpeed * 0.6f, Lifetime = feel.particleLifetime * 1.2f, Size = feel.particleSize * 2.2f,
                    AngleDegrees = 90f, SpreadDegrees = 360f, SpeedJitter = 0.3f,
                });
            }
        }

        private void OnCoin(Vector3 position)
        {
            var feel = FeelConfig.Current;
            pool.Emit(new VfxBurst
            {
                Position = position, Count = VfxQuality.Count(feel.particlesCoin, Quality), Color = feel.starColor, Shape = VfxShape.Square,
                Speed = feel.particleSpeed * 0.8f, Lifetime = feel.particleLifetime * 0.8f, Size = feel.particleSize,
                AngleDegrees = 90f, SpreadDegrees = 360f, Gravity = 2f, SpeedJitter = 0.4f,
            });
        }

        // ---------- Chết / boss / ải ----------

        private void OnDied(DeathCause cause)
        {
            // Rơi vực / hết giờ: không hit-stop, không rung (không phải "trúng đòn").
            if (cause == DeathCause.Fall || cause == DeathCause.TimeUp) return;
            var feel = FeelConfig.Current;
            TimeScaleService.HitStop(feel.hitStopDeathSeconds);
            CameraShake.Add(feel.shakeDeath);
        }

        private void OnBossSkill(Vector3 position) => CameraShake.Add(FeelConfig.Current.shakeBossSkill);

        private void OnRespawned()
        {
            stompChain.Reset();
            if (CameraShake.Instance != null) CameraShake.Instance.Clear();
            pool.Clear();
        }

        private void OnStageStarted(int index, int total, StageType type, int biome) => OnRespawned();
    }
}
