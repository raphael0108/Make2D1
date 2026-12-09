namespace Poinpy.Gameplay
{
    /// <summary>
    /// Seam camera (PHASE5_PLAN §3.2): thay cách <see cref="GameCameraRig"/> chọn độ cao bám và cỡ ortho. Solo không gán (rig tự tính như cũ);
    /// Co-op gán bộ đóng khung theo hai người (<c>CoopCameraRig</c>).
    /// </summary>
    public interface ICameraFramingProvider
    {
        /// <summary>Độ cao thế giới mà camera bám tới (rig vẫn áp luật chỉ-đi-lên).</summary>
        float FocusY { get; }

        /// <summary>Cỡ ortho (nửa chiều cao) cho tỉ lệ <paramref name="aspect"/> = rộng/cao; ≤ 0 = để rig tự tính theo bề rộng màn chơi.</summary>
        float OrthoSize(float aspect);
    }
}
