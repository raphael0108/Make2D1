using System.Collections.Generic;

namespace Poinpy.Run
{
    /// <summary>
    /// Luật gộp điểm nhiều người của một ải (Co-op). Solo không có (null) → điểm ải = điểm người duy nhất.
    /// <see cref="StageSession"/> giữ combo + điểm RIÊNG từng người rồi hỏi luật này ra điểm đội.
    /// </summary>
    public interface ITeamScoring
    {
        /// <summary>Số lần cứu bạn đã tính cho đội (đưa vào kết quả run).</summary>
        int Rescues { get; }

        /// <summary>Điểm đội của ải từ điểm thô từng người (đã nhân combo + độ cao riêng).</summary>
        double Combine(IReadOnlyList<double> playerStageScores);
    }
}
