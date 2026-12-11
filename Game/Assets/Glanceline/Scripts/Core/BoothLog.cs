using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Glanceline.Core
{
    /// <summary>One finished run as the event team sees it in the CSV export.</summary>
    public sealed class BoothRun
    {
        public DateTime LocalTime;
        public string Initials = "";
        public int Score;
        public float Tracking;
        public float Callouts;
        public int AverageReactionMs;
        public int FalseAlarms;
        public int TunnelVision;
        public string Archetype = "";
        public string BlindSide = "";
        public bool Completed = true;
    }

    /// <summary>CSV rows plus a per-hour summary so booth staff can report engagement after an event.</summary>
    public static class BoothLog
    {
        public const string Header =
            "local_time,initials,score,tracking_pct,callout_pct,avg_reaction_ms,false_alarms,tunnel_vision,archetype,blind_side,completed";

        public static string ToCsvRow(BoothRun r)
        {
            if (r == null)
            {
                throw new ArgumentNullException(nameof(r));
            }

            var ci = CultureInfo.InvariantCulture;
            return string.Join(",",
                r.LocalTime.ToString("yyyy-MM-dd HH:mm:ss", ci),
                Escape(r.Initials),
                r.Score.ToString(ci),
                Math.Round(r.Tracking * 100f).ToString(ci),
                Math.Round(r.Callouts * 100f).ToString(ci),
                r.AverageReactionMs.ToString(ci),
                r.FalseAlarms.ToString(ci),
                r.TunnelVision.ToString(ci),
                Escape(r.Archetype),
                Escape(r.BlindSide),
                r.Completed ? "1" : "0");
        }

        /// <summary>Plain-text summary: total runs, completion rate, average score, runs per hour.</summary>
        public static string Summary(IList<BoothRun> runs)
        {
            var ci = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            int total = runs?.Count ?? 0;
            sb.AppendLine("Glanceline booth summary");
            sb.AppendLine("runs," + total.ToString(ci));
            if (total == 0)
            {
                return sb.ToString();
            }

            int completed = 0;
            long scoreSum = 0;
            int best = 0;
            var perHour = new SortedDictionary<string, int>(StringComparer.Ordinal);
            foreach (var r in runs)
            {
                if (r.Completed)
                {
                    completed++;
                    scoreSum += r.Score;
                    best = Math.Max(best, r.Score);
                }

                string hour = r.LocalTime.ToString("yyyy-MM-dd HH:00", ci);
                perHour.TryGetValue(hour, out int n);
                perHour[hour] = n + 1;
            }

            sb.AppendLine("completed," + completed.ToString(ci));
            sb.AppendLine("average_score," + (completed == 0 ? 0 : scoreSum / completed).ToString(ci));
            sb.AppendLine("best_score," + best.ToString(ci));
            sb.AppendLine("hour,runs");
            foreach (var kv in perHour)
            {
                sb.AppendLine(kv.Key + "," + kv.Value.ToString(ci));
            }

            return sb.ToString();
        }

        /// <summary>Parses rows written by <see cref="ToCsvRow"/>. Bad lines are skipped.</summary>
        public static List<BoothRun> Parse(IEnumerable<string> lines)
        {
            var ci = CultureInfo.InvariantCulture;
            var list = new List<BoothRun>();
            if (lines == null)
            {
                return list;
            }

            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith("local_time", StringComparison.Ordinal))
                {
                    continue;
                }

                var f = line.Split(',');
                if (f.Length < 11)
                {
                    continue;
                }

                if (!DateTime.TryParseExact(f[0], "yyyy-MM-dd HH:mm:ss", ci, DateTimeStyles.None, out var t))
                {
                    continue;
                }

                int.TryParse(f[2], NumberStyles.Integer, ci, out int score);
                float.TryParse(f[3], NumberStyles.Float, ci, out float tracking);
                float.TryParse(f[4], NumberStyles.Float, ci, out float callouts);
                int.TryParse(f[5], NumberStyles.Integer, ci, out int rt);
                int.TryParse(f[6], NumberStyles.Integer, ci, out int fa);
                int.TryParse(f[7], NumberStyles.Integer, ci, out int tv);
                list.Add(new BoothRun
                {
                    LocalTime = t, Initials = f[1], Score = score, Tracking = tracking / 100f,
                    Callouts = callouts / 100f, AverageReactionMs = rt, FalseAlarms = fa, TunnelVision = tv,
                    Archetype = f[8], BlindSide = f[9], Completed = f[10] == "1"
                });
            }

            return list;
        }

        private static string Escape(string s)
        {
            // Values are short codes; commas or quotes would only come from a corrupted file.
            return string.IsNullOrEmpty(s) ? "" : s.Replace(",", " ").Replace("\"", "");
        }
    }
}
