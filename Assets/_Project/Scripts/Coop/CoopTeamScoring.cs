using System.Collections.Generic;
using Poinpy.Run;

namespace Poinpy.Coop
{
    /// <summary>
    /// Cầu nối <see cref="ITeamScoring"/> (Runtime) ↔ <see cref="TeamScore"/>: điểm đội của ải = tổng điểm riêng 2 người × hệ số cứu (GDD #3).
    /// Hệ số cứu là hệ số TẠI THỜI ĐIỂM chốt từng ải (số cứu tích luỹ cả run), nên cứu ở ải sau không nhân ngược lên ải trước.
    /// </summary>
    public sealed class CoopTeamScoring : ITeamScoring
    {
        private readonly TeamScore team;

        public CoopTeamScoring(float bonusPerSave, float multiplierCap) => team = new TeamScore(bonusPerSave, multiplierCap);

        public int Rescues => team.Rescues;
        public float Multiplier => team.CurrentMultiplier;

        public void AddRescue() => team.AddRescue();

        public double Combine(IReadOnlyList<double> playerStageScores)
        {
            for (var i = 0; i < TeamScore.PlayerCount; i++)
                team.SetPlayerScore(i, i < playerStageScores.Count ? playerStageScores[i] : 0d);
            return team.Total;
        }
    }
}
