using System;
using System.Collections.Generic;

namespace Poinpy.Run
{
    /// <summary>
    /// Máy trạng thái FTUE thuần (PHASE4_PLAN §3.2). Mỗi bước có luật hoàn thành thật; tín hiệu chỉ tính khi khớp bước hiện tại.
    /// Chết → bộ đếm bước về 0 (trừ yêu cầu keepOnReset) + <see cref="StepReset"/>; không bao giờ thua. <see cref="Finished"/> phát đúng một lần.
    /// Thời gian đọc chữ (<see cref="TutorialStepSpec.minShowSeconds"/>) do bên ngoài cấp qua <see cref="Tick"/> (giây thật) nên test được.
    /// </summary>
    public class TutorialFlow
    {
        private readonly IReadOnlyList<TutorialStepSpec> steps;
        private int[] counts = Array.Empty<int>();
        private float elapsed;
        private int last;

        public TutorialFlow(IReadOnlyList<TutorialStepSpec> steps)
        {
            this.steps = steps ?? throw new ArgumentNullException(nameof(steps));
        }

        public event Action<TutorialStepSpec> StepStarted;
        public event Action<TutorialStepSpec> StepCompleted;
        public event Action<TutorialStepSpec> StepReset;
        /// <summary>Tham số: true nếu kết thúc do Bỏ qua.</summary>
        public event Action<bool> Finished;

        public int Index { get; private set; } = -1;
        public bool IsFinished { get; private set; }
        public bool IsRunning => Index >= 0 && !IsFinished;
        public bool Skipped { get; private set; }
        public TutorialStepSpec Current => IsRunning ? steps[Index] : null;
        public float StepElapsed => elapsed;

        /// <summary>Bộ đếm của yêu cầu thứ <paramref name="requirement"/> trong bước hiện tại.</summary>
        public int Progress(int requirement) =>
            IsRunning && requirement >= 0 && requirement < counts.Length ? counts[requirement] : 0;

        /// <summary>Chạy từ bước <paramref name="first"/> tới <paramref name="lastStep"/> (chỉ số, gồm cả hai).</summary>
        public void Begin(int first, int lastStep)
        {
            if (steps.Count == 0) throw new InvalidOperationException("Không có bước nào.");
            last = Math.Min(Math.Max(first, lastStep), steps.Count - 1);
            IsFinished = false;
            Skipped = false;
            StartStep(Math.Max(0, Math.Min(first, last)));
        }

        public void Begin() => Begin(0, steps.Count - 1);

        /// <summary>Cộng thời gian thật; bước đã đủ yêu cầu nhưng chưa đủ minShowSeconds sẽ hoàn thành ở đây.</summary>
        public void Tick(float unscaledDeltaTime)
        {
            if (!IsRunning || unscaledDeltaTime <= 0f) return;
            elapsed += unscaledDeltaTime;
            TryComplete();
        }

        public void Notify(TutorialSignal signal)
        {
            if (!IsRunning) return;
            var step = steps[Index];

            if (signal.Kind == TutorialSignalKind.Died)
            {
                ResetCounts(step);
                StepReset?.Invoke(step);
                return;
            }

            var reqs = step.requirements;
            for (var i = 0; i < reqs.Length; i++)
            {
                if (counts[i] >= reqs[i].count) continue; // đã đủ
                if (reqs[i].Matches(signal)) counts[i]++;
                if (step.ordered) break; // yêu cầu sau chỉ tính khi yêu cầu này xong
            }
            TryComplete();
        }

        /// <summary>Bỏ qua toàn bộ (sau khi người chơi đã xác nhận). Không làm gì nếu đã kết thúc.</summary>
        public void Skip()
        {
            if (!IsRunning) return;
            Skipped = true;
            IsFinished = true;
            Finished?.Invoke(true);
        }

        private bool RuleSatisfied()
        {
            var reqs = steps[Index].requirements;
            for (var i = 0; i < reqs.Length; i++)
                if (counts[i] < reqs[i].count) return false;
            return true;
        }

        private void TryComplete()
        {
            if (!IsRunning) return;
            var step = steps[Index];
            if (!RuleSatisfied() || elapsed < step.minShowSeconds) return;

            StepCompleted?.Invoke(step);
            if (Index >= last)
            {
                IsFinished = true;
                Finished?.Invoke(false);
                return;
            }
            StartStep(Index + 1);
        }

        private void StartStep(int index)
        {
            Index = index;
            elapsed = 0f;
            counts = new int[steps[index].requirements.Length];
            StepStarted?.Invoke(steps[index]);
        }

        private void ResetCounts(TutorialStepSpec step)
        {
            for (var i = 0; i < counts.Length; i++)
                if (!step.requirements[i].keepOnReset) counts[i] = 0;
        }
    }
}
