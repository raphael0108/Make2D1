namespace Poinpy.Core
{
    /// <summary>
    /// Static handoff Hub → CoopGame (Phase 5d): "2 người – 1 máy" + skin P2 (Q10). Giữ nguyên suốt phiên co-op (Chơi lại cũng vào CoopGame);
    /// Hub xoá khi mở lại. Runtime chỉ biết cờ này, không biết gì về dây/đội (Poinpy.Coop đọc).
    /// </summary>
    public static class CoopLaunchIntent
    {
        public static bool Active { get; private set; }

        /// <summary>Skin P2 chọn ở Hub; rỗng = dùng cùng skin P1.</summary>
        public static string P2SkinId { get; private set; }

        public static void Begin(string p2SkinId)
        {
            Active = true;
            P2SkinId = p2SkinId;
        }

        public static void Clear()
        {
            Active = false;
            P2SkinId = null;
        }

        /// <summary>Scene chơi của run kế (Chơi lại, vào run).</summary>
        public static SceneId RunScene => Active ? SceneId.CoopGame : SceneId.Game;
    }
}
