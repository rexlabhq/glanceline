using System;
using System.Collections.Generic;

namespace Glanceline.Core
{
    [Serializable]
    public sealed class LeaderboardEntry
    {
        public string initials = "AAA";
        public int score;
        public long unixSeconds;
        /// <summary>Local calendar day, yyyy-MM-dd. "Today" boards filter on this.</summary>
        public string localDate = "";
        public float tracking;
        public float callouts;
        public string archetype = "";
    }

    [Serializable]
    public sealed class LeaderboardData
    {
        public int version = 1;
        public List<LeaderboardEntry> entries = new List<LeaderboardEntry>();
    }

    /// <summary>Offline high-score table: today's board and all-time board from one list.</summary>
    public sealed class Leaderboard
    {
        private readonly int _maxEntries;

        public Leaderboard(LeaderboardData data, int maxEntries = 2000)
        {
            Data = data ?? new LeaderboardData();
            if (Data.entries == null)
            {
                Data.entries = new List<LeaderboardEntry>();
            }

            Data.entries.RemoveAll(e => e == null);
            _maxEntries = Math.Max(10, maxEntries);
        }

        public LeaderboardData Data { get; }

        public int Count => Data.entries.Count;

        /// <summary>Adds the entry and returns its 1-based rank on that day's board.</summary>
        public int Add(LeaderboardEntry entry)
        {
            if (entry == null)
            {
                throw new ArgumentNullException(nameof(entry));
            }

            Data.entries.Add(entry);
            Prune();
            return RankOf(entry);
        }

        /// <summary>Rank a new score would get today. Ties go to the earlier run.</summary>
        public int RankForScore(int score, string localDate)
        {
            int better = 0;
            foreach (var e in Data.entries)
            {
                if (e.localDate == localDate && e.score >= score)
                {
                    better++;
                }
            }

            return better + 1;
        }

        public List<LeaderboardEntry> TopForDay(string localDate, int count)
        {
            var list = Data.entries.FindAll(e => e.localDate == localDate);
            SortBest(list);
            return Take(list, count);
        }

        public List<LeaderboardEntry> TopAllTime(int count)
        {
            var list = new List<LeaderboardEntry>(Data.entries);
            SortBest(list);
            return Take(list, count);
        }

        public int PlaysOnDay(string localDate)
        {
            int n = 0;
            foreach (var e in Data.entries)
            {
                if (e.localDate == localDate)
                {
                    n++;
                }
            }

            return n;
        }

        public int ClearDay(string localDate) => Data.entries.RemoveAll(e => e.localDate == localDate);

        private int RankOf(LeaderboardEntry entry)
        {
            var day = TopForDay(entry.localDate, int.MaxValue);
            return day.IndexOf(entry) + 1;
        }

        private void Prune()
        {
            if (Data.entries.Count <= _maxEntries)
            {
                return;
            }

            SortBest(Data.entries);
            Data.entries.RemoveRange(_maxEntries, Data.entries.Count - _maxEntries);
        }

        private static void SortBest(List<LeaderboardEntry> list)
        {
            // List.Sort is not stable, so break ties on time explicitly.
            list.Sort((a, b) =>
            {
                int c = b.score.CompareTo(a.score);
                return c != 0 ? c : a.unixSeconds.CompareTo(b.unixSeconds);
            });
        }

        private static List<LeaderboardEntry> Take(List<LeaderboardEntry> list, int count)
        {
            if (count < list.Count)
            {
                list.RemoveRange(count, list.Count - count);
            }

            return list;
        }
    }
}
