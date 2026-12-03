using System;

namespace Poinpy.Core
{
    /// <summary>Quảng cáo có thưởng. Bản thật (AdMob…) thay <c>FakeRewardedAd</c> ở Phase sau mà không đổi nơi gọi.</summary>
    public interface IRewardedAdService
    {
        bool IsShowing { get; }

        /// <summary>Hiện quảng cáo; đúng một trong hai callback được gọi khi kết thúc.</summary>
        /// <param name="onRewarded">Xem xong, nhận thưởng.</param>
        /// <param name="onFailed">Thất bại hoặc người chơi huỷ.</param>
        void Show(Action onRewarded, Action onFailed);
    }
}
