namespace Poinpy.Gameplay
{
    /// <summary>
    /// "Đáp xuống mặt trên của đất/platform" (GDD §10 #34): vận tốc dọc ≤ 0 (cộng sai số solver nhỏ) và
    /// pháp tuyến tiếp xúc hướng lên (normal.y ≥ ngưỡng). Bay xuyên platform một chiều từ dưới lên,
    /// chạm cạnh hoặc đáy platform đều không thoả.
    /// </summary>
    public static class LandingRules
    {
        /// <summary>Sai số cho phép của vận tốc dọc khi đứng yên (solver có thể để lại ~0.0x).</summary>
        public const float VelocityTolerance = 0.05f;

        public static bool IsLanding(float velocityY, float contactNormalY, float normalThreshold) =>
            velocityY <= VelocityTolerance && contactNormalY >= normalThreshold;
    }
}
