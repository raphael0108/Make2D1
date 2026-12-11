using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>Chọn người boss nhắm (Co-op, Q12). Solo không có (null) → boss luôn nhắm người chơi duy nhất.</summary>
    public interface IBossAim
    {
        /// <summary>Gọi mỗi lần boss bắt đầu báo hiệu một skill: người bị nhắm lần này (null = không còn ai sống).</summary>
        PlayerLife PickTarget();

        /// <summary>Màu vùng cảnh báo cho người bị nhắm (null = giữ màu gốc của skill).</summary>
        Color? TintFor(PlayerLife target);

        /// <summary>Còn ít nhất một người sống (hết = boss ngừng ra đòn).</summary>
        bool AnyAlive { get; }
    }
}
