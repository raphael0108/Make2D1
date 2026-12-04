namespace Poinpy.Gameplay
{
    /// <summary>
    /// Số lần dẫm điểm yếu còn lại của boss (GDD #45: 3 lần). Sau mỗi lần trúng có khoảng bất tử ngắn
    /// để một lần chạm kéo dài (OnCollisionStay) không bị tính nhiều lần. Thuần – không phụ thuộc Unity.
    /// </summary>
    public class BossHealth
    {
        private readonly float invulnerableSeconds;
        private float invulnerableUntil = float.NegativeInfinity;

        public BossHealth(int hitsRequired, float invulnerableSeconds)
        {
            Required = hitsRequired < 1 ? 1 : hitsRequired;
            Remaining = Required;
            this.invulnerableSeconds = invulnerableSeconds < 0f ? 0f : invulnerableSeconds;
        }

        public int Required { get; }
        public int Remaining { get; private set; }
        public bool IsDefeated => Remaining <= 0;

        public bool IsInvulnerable(float now) => now < invulnerableUntil;

        /// <returns>true nếu cú dẫm được tính (không bất tử, chưa bị hạ).</returns>
        public bool TryHit(float now)
        {
            if (IsDefeated || IsInvulnerable(now)) return false;
            Remaining--;
            invulnerableUntil = now + invulnerableSeconds;
            return true;
        }
    }
}
