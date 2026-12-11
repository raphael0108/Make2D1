using System;
using System.Collections.Generic;
using Poinpy.Core;

namespace Poinpy.Meta
{
    /// <summary>Kết quả chốt một run để ghi sổ.</summary>
    public readonly struct RunSummary
    {
        public readonly int Score;
        public readonly int BiomeIndex;
        public readonly bool Won;
        public readonly string SkinId;
        /// <summary>false (Co-op, Q14): không ghi Xếp hạng nhưng vẫn cộng bộ đếm/thành tựu cho chủ máy.</summary>
        public readonly bool Ranked;

        public RunSummary(int score, int biomeIndex, bool won, string skinId, bool ranked = true)
        {
            Ranked = ranked;
            Score = score;
            BiomeIndex = biomeIndex;
            Won = won;
            SkinId = skinId;
        }
    }

    /// <summary>Kết quả ghi sổ: hạng trong top 10 (−1 = không vào), có phải kỷ lục mới, thành tựu vừa mở.</summary>
    public sealed class RunRecordResult
    {
        public int Rank = -1;
        public bool NewRecord;
        public readonly List<AchievementDef> Unlocked = new List<AchievementDef>();
    }

    /// <summary>
    /// Chốt run vào save (thuần, một lần trong <c>SaveSystem.Transact</c>): cộng bộ đếm của run (<c>pending</c>) + run đã chơi/thắng,
    /// ghi bảng xếp hạng, đánh dấu run vừa chơi, mở thành tựu. Gọi đúng một lần mỗi run (GameFlowController.Settle đã chặn lặp bằng RunRewards.Settled).
    /// </summary>
    public static class RunRecorder
    {
        public static RunRecordResult Apply(SaveData data, PlayerStats pending, RunSummary run, long nowTicks,
            AchievementTable table, Func<string, bool> isLegendary)
        {
            var result = new RunRecordResult();
            data.stats ??= new PlayerStats();
            if (pending != null) data.stats.Add(pending);
            data.stats.Add(new PlayerStats
            {
                runsPlayed = 1,
                runsWon = run.Won ? 1 : 0,
                bossBiomeMask = run.Won && run.BiomeIndex >= 0 && run.BiomeIndex < 30 ? 1 << run.BiomeIndex : 0,
            });

            data.leaderboard ??= new List<LeaderboardEntry>();
            if (!run.Ranked)
            {
                result.Rank = -1;
                result.Unlocked.AddRange(AchievementTracker.Unlock(data, null, table ?? AchievementTable.Current, isLegendary));
                return result;
            }
            var entry = new LeaderboardEntry
            {
                score = run.Score,
                biomeIndex = run.BiomeIndex,
                won = run.Won,
                skinId = run.SkinId,
                dateTicks = LocalLeaderboard.UniqueTicks(data.leaderboard, nowTicks),
            };
            result.Rank = LocalLeaderboard.Submit(data.leaderboard, entry, out result.NewRecord);
            data.lastRunTicks = result.Rank >= 0 ? entry.dateTicks : 0L;

            result.Unlocked.AddRange(AchievementTracker.Unlock(data, null, table ?? AchievementTable.Current, isLegendary));
            return result;
        }
    }
}
