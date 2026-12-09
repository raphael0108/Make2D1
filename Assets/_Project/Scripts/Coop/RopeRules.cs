using System;

namespace Poinpy.Coop
{
    /// <summary>Trạng thái dây theo khoảng cách hai người.</summary>
    public enum RopeTension
    {
        Slack,
        Taut,
    }

    /// <summary>
    /// Luật dây Co-op thuần (PHASE5_PLAN §3.3, GDD §10 #75). Độ dài hiệu dụng = <c>độ dài gốc × (1 + RopeRangeBonus)</c>;
    /// độ dài chùng co giãn theo cùng hệ số để tỉ lệ chùng/căng không đổi khi có buff.
    /// </summary>
    public static class RopeRules
    {
        public static float EffectiveMaxLength(float baseMaxLength, float rangeBonus) =>
            Math.Max(0f, baseMaxLength) * (1f + Math.Max(0f, rangeBonus));

        /// <summary>Độ dài bắt đầu căng; luôn ≤ độ dài tối đa hiệu dụng.</summary>
        public static float EffectiveSlackLength(float baseSlackLength, float baseMaxLength, float rangeBonus)
        {
            var slack = Math.Max(0f, baseSlackLength) * (1f + Math.Max(0f, rangeBonus));
            return Math.Min(slack, EffectiveMaxLength(baseMaxLength, rangeBonus));
        }

        public static RopeTension TensionAt(float distance, float slackLength) =>
            distance > slackLength ? RopeTension.Taut : RopeTension.Slack;

        /// <summary>
        /// Độ lớn lực lò xo kéo hai người lại gần nhau (luôn ≥ 0): 0 khi còn chùng;
        /// <c>k × (khoảng cách − chùng) + c × tốc độ giãn ra dọc dây</c> khi căng. Giảm chấn chỉ cản chuyển động giãn ra
        /// (tốc độ dương), không bao giờ biến thành lực đẩy.
        /// </summary>
        /// <param name="separationSpeed">Tốc độ khoảng cách giữa hai người đang tăng (units/s, âm = đang lại gần).</param>
        public static float SpringForce(float distance, float slackLength, float stiffness, float damping, float separationSpeed)
        {
            var stretch = distance - slackLength;
            if (stretch <= 0f) return 0f;
            var damp = Math.Max(0f, separationSpeed) * damping;
            return Math.Max(0f, stretch * stiffness + damp);
        }

        /// <summary>
        /// Có nên tự cuộn dây kéo người kia lên không (Q6): một người neo trên đất, người kia không đứng đất,
        /// dây đã căng và đã treo đủ <paramref name="reelDelay"/> giây.
        /// </summary>
        public static bool ShouldReel(bool anchorGrounded, bool otherGrounded, RopeTension tension, float hangSeconds, float reelDelay) =>
            anchorGrounded && !otherGrounded && tension == RopeTension.Taut && hangSeconds >= reelDelay;

        /// <summary>Độ dài mục tiêu sau một bước cuộn (không nhỏ hơn <paramref name="minLength"/>).</summary>
        public static float ReelLength(float currentLength, float reelSpeed, float dt, float minLength) =>
            Math.Max(minLength, currentLength - Math.Max(0f, reelSpeed) * Math.Max(0f, dt));

        /// <summary>Người treo có "đang bị dây giữ" không (không chết vì rơi vực): người kia neo trên đất và dây căng.</summary>
        public static bool IsHeld(bool partnerAnchored, RopeTension tension) =>
            partnerAnchored && tension == RopeTension.Taut;

        /// <summary>Người đứng đất (điểm neo) nặng hơn <paramref name="anchorMassRatio"/> lần để không bị kéo tuột.</summary>
        public static float EffectiveMass(float baseMass, bool anchored, float anchorMassRatio) =>
            anchored ? baseMass * Math.Max(1f, anchorMassRatio) : baseMass;

        /// <summary>
        /// <c>orthographicSize</c> nhỏ nhất để thấy trọn người treo ở độ dài dây tối đa: nửa (dây + lề) chiều dọc.
        /// <c>coopZoomMax</c> phải ≥ giá trị này (PHASE5_PLAN §3.4).
        /// </summary>
        public static float MinZoomMaxForRope(float effectiveMaxLength, float padding) =>
            (Math.Max(0f, effectiveMaxLength) + Math.Max(0f, padding)) * 0.5f;

        /// <summary>Độ võng (units) của dây chùng dài <paramref name="restLength"/> giữa hai điểm cách nhau <paramref name="distance"/>: đỉnh tam giác cân. 0 khi đã căng.</summary>
        public static float SagDepth(float distance, float restLength)
        {
            var d = Math.Max(0f, distance);
            var l = Math.Max(0f, restLength);
            return d >= l ? 0f : (float)Math.Sqrt(l * l - d * d) * 0.5f;
        }

        /// <summary>Độ lệch xuống dưới tại vị trí <paramref name="t"/> (0..1) dọc dây: parabol, 0 ở hai đầu, <paramref name="depth"/> ở giữa.</summary>
        public static float SagOffset(float t, float depth)
        {
            t = Math.Min(1f, Math.Max(0f, t));
            return depth * 4f * t * (1f - t);
        }
    }
}
