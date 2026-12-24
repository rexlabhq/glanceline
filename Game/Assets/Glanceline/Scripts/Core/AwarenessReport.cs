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
        public const int MinThreatsPerSide = 4;

        /// <summary>How far a side must trail the other three together to be called a blind side.</summary>
        public const float BlindSideGap = 0.25f;

        /// <summary>The gap must also be this many standard errors, so luck alone rarely names a side.</summary>
        public const float BlindSideSigma = 2.4f;

        /// <summary>Below this share of both targets a run counts as warming up.</summary>
        public const float WarmingUpShare = 0.7f;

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
            float aim = tracking / Math.Max(0.01f, cfg.goodTrackingRatio);
            float eyes = threatsResolved > 0 ? callout / Math.Max(0.01f, cfg.goodCalloutRatio) : 0f;
            if (aim >= 1f && eyes >= 1f)
            {
                return Archetype.HawkEye;
            }

            if (aim < WarmingUpShare && eyes < WarmingUpShare)
            {
                return Archetype.WarmingUp;
            }

            // Not there on both yet: name the skill that is further along.
            return aim >= eyes ? Archetype.LaserFocus : Archetype.Scanner;
        }

        /// <summary>
        /// The side with the lowest call rate, but only when the gap to the other sides is larger than chance
        /// would usually produce. A round has few threats per side, so a plain percentage gap names a "blind
        /// side" for most players who do not have one (see tools/balance).
        /// </summary>
        public static Direction? FindBlindSide(RoundStats stats)
        {
            Direction? worstSide = null;
            float worst = 2f;
            int threats = 0;
            int hits = 0;
            foreach (var d in DirectionUtil.All)
            {
                threats += stats.ThreatsByDirection[(int)d];
                hits += stats.HitsByDirection[(int)d];
                float ratio = stats.DirectionRatio(d);
                if (stats.ThreatsByDirection[(int)d] >= MinThreatsPerSide && ratio < worst)
                {
                    worst = ratio;
                    worstSide = d;
                }
            }

            if (worstSide == null)
            {
                return null;
            }

            int n = stats.ThreatsByDirection[(int)worstSide.Value];
            int others = threats - n;
            if (others < MinThreatsPerSide)
            {
                return null;
            }

            float rest = (float)(hits - stats.HitsByDirection[(int)worstSide.Value]) / others;
            float gap = rest - worst;
            float pooled = (float)hits / threats;
            double chance = Math.Sqrt(pooled * (1f - pooled) * (1f / n + 1f / others));
            return gap >= BlindSideGap && gap >= BlindSideSigma * chance ? worstSide : null;
        }

        private static string ComposeNote(AwarenessReport r, RoundStats stats)
        {
            var parts = new List<string>(3);
            switch (r.Archetype)
            {
                case Archetype.HawkEye:
                    parts.Add("You kept your aim and still read the edges. That is map awareness.");
                    break;
                case Archetype.LaserFocus:
                    parts.Add(r.TunnelVisionMisses > 0
                        ? string.Format(CultureInfo.InvariantCulture,
                            "Your aim is ahead of your eyes: tunnel vision cost you {0} call{1}. Keep glancing at the edges.",
                            r.TunnelVisionMisses, r.TunnelVisionMisses == 1 ? "" : "s")
                        : "Your aim is ahead of your eyes. Let them leave the crosshair for a split second.");
                    break;
                case Archetype.Scanner:
                    parts.Add("You read the edges well. Now keep your crosshair home while your eyes do the work.");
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
                parts.Add(string.Format(CultureInfo.InvariantCulture, "Hold fire on allies: {0} ally presses.", r.AllyPresses));
            }
            else if (r.Hits >= 5 && r.AverageReactionMs > 0 && r.AverageReactionMs < 450)
            {
                parts.Add(string.Format(CultureInfo.InvariantCulture, "Fast hands: {0} ms average call.", r.AverageReactionMs));
            }

            return string.Join(" ", parts);
        }
    }
}
