using System;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Số lần phóng trên không còn lại (§2). Ăn quả/diệt quái hồi N lần nhưng không vượt tối đa (#13);
    /// chạm đất hồi đầy. Thuần C# để test.
    /// </summary>
    public class LaunchCharges
    {
        public int Max { get; private set; }
        public int Remaining { get; private set; }
        public bool HasCharge => Remaining > 0;

        public LaunchCharges(int max)
        {
            Max = Math.Max(0, max);
            Remaining = Max;
        }

        /// <summary>Đổi tối đa (buff skin Legendary +1…), giữ số còn lại trong giới hạn mới.</summary>
        public void SetMax(int max)
        {
            Max = Math.Max(0, max);
            Remaining = Math.Min(Remaining, Max);
        }

        public bool TryConsume()
        {
            if (Remaining <= 0) return false;
            Remaining--;
            return true;
        }

        public void Refill(int amount)
        {
            if (amount <= 0) return;
            Remaining = Math.Min(Remaining + amount, Max);
        }

        public void RefillAll() => Remaining = Max;
    }
}
