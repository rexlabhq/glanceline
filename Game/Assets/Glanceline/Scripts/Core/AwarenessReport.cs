using System;
using System.Collections.Generic;
using System.Globalization;

namespace Glanceline.Core
{
    /// <summary>
    /// The end-of-round "coach card": what the player did well, where their blind side is,
    /// and one or two plain sentences of advice. Built only from <see cref="RoundStats"/>.
    /// </summary>
    public sealed class AwarenessReport
    {
        /// <summary>Minimum threats on a side before we judge that side.</summary>
        public const int MinThreatsPerSide = 2;

        /// <summary>How far a side must trail the best side to be called a blind side.</summary>
        public const float BlindSideGap = 0.25f;

        public int Score;
        public float TrackingRatio;
        public float CalloutRatio;
        public int Hits;
        public int ThreatsResolved;
        public int AverageReactionMs;
        public int BestReactionMs;
        public int FalseAlarms;
        public int AllyPresses;
        public int TunnelVisionMisses;
        public int LockedCalls;
        public int MaxCombo;
        public readonly float[] SideRatios = new float[DirectionUtil.Count];
        public Direction? BlindSide;
        public Archetype Archetype;
        public string CoachNote = "";

        public static AwarenessReport Build(RoundStats stats, int score, GameConfig cfg)
        {
            if (stats == null)
            {
                throw new ArgumentNullException(nameof(stats));
            }

            if (cfg == null)
            {
                throw new ArgumentNullException(nameof(cfg));
            }

            var r = new AwarenessReport
            {
                Score = score,
                TrackingRatio = stats.TrackingRatio,
                CalloutRatio = stats.CalloutRatio,
                Hits = stats.Hits,
                ThreatsResolved = stats.Hits + stats.Misses,
                AverageReactionMs = (int)Math.Round(stats.AverageReaction * 1000f),
                BestReactionMs = stats.Hits == 0 ? 0 : (int)Math.Round(stats.BestReaction * 1000f),
                FalseAlarms = stats.FalseAlarms,
                AllyPresses = stats.AllyPresses,
                TunnelVisionMisses = stats.TunnelVisionMisses,
                LockedCalls = stats.LockedCalls,
                MaxCombo = stats.MaxComboSteps
            };

            foreach (var d in DirectionUtil.All)
            {
                r.SideRatios[(int)d] = stats.DirectionRatio(d);
            }

            r.BlindSide = FindBlindSide(stats);
            r.Archetype = Classify(r.TrackingRatio, r.CalloutRatio, r.ThreatsResolved, cfg);
            r.CoachNote = ComposeNote(r, stats);
            return r;
        }

        public static Archetype Classify(float tracking, float callout, int threatsResolved, GameConfig cfg)
        {
            bool aim = tracking >= cfg.goodTrackingRatio;
            bool eyes = threatsResolved > 0 && callout >= cfg.goodCalloutRatio;
            if (aim && eyes)
            {
                return Archetype.HawkEye;
            }

            if (aim)
            {
                return Archetype.LaserFocus;
            }

            return eyes ? Archetype.Scanner : Archetype.WarmingUp;
        }

        public static Direction? FindBlindSide(RoundStats stats)
        {
            float best = -1f;
            float worst = 2f;
            Direction? worstSide = null;
            foreach (var d in DirectionUtil.All)
            {
                if (stats.ThreatsByDirection[(int)d] < MinThreatsPerSide)
                {
                    continue;
                }

                float ratio = stats.DirectionRatio(d);
                best = Math.Max(best, ratio);
                if (ratio < worst)
                {
                    worst = ratio;
                    worstSide = d;
                }
            }

            if (worstSide == null || best < 0f)
            {
                return null;
            }

            return best - worst >= BlindSideGap ? worstSide : null;
        }

        private static string ComposeNote(AwarenessReport r, RoundStats stats)
        {
            var parts = new List<string>(3);
            switch (r.Archetype)
            {
                case Archetype.HawkEye:
                    parts.Add("You tracked and called at the same time. That is pro-level awareness.");
                    break;
                case Archetype.LaserFocus:
                    parts.Add(r.TunnelVisionMisses > 0
                        ? string.Format(CultureInfo.InvariantCulture,
                            "Great aim, but tunnel vision cost you {0} call{1}. Glance at the edges every two seconds.",
                            r.TunnelVisionMisses, r.TunnelVisionMisses == 1 ? "" : "s")
                        : "Great aim. Now let your eyes leave the crosshair for a split second.");
                    break;
                case Archetype.Scanner:
                    parts.Add("You catch almost everything. Now keep your crosshair home while your eyes do the work.");
                    break;
                default:
                    parts.Add("Lock the core first, then start glancing at the edges. Run two always feels easier.");
                    break;
            }

            if (r.BlindSide.HasValue)
            {
                var d = r.BlindSide.Value;
                parts.Add(string.Format(CultureInfo.InvariantCulture, "Blind side: {0} ({1}/{2} calls).",
                    d.SideName(), stats.HitsByDirection[(int)d], stats.ThreatsByDirection[(int)d]));
            }
            else if (r.AllyPresses >= 3)
            {
                parts.Add(string.Format(CultureInfo.InvariantCulture, "Hold fire on blue: {0} ally presses.", r.AllyPresses));
            }
            else if (r.Hits >= 5 && r.AverageReactionMs > 0 && r.AverageReactionMs < 450)
            {
                parts.Add(string.Format(CultureInfo.InvariantCulture, "Fast hands: {0} ms average call.", r.AverageReactionMs));
            }

            return string.Join(" ", parts);
        }
    }
}
