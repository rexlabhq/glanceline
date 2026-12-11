using System;

namespace Glanceline.Core
{
    /// <summary>Raw counters collected during one round. The report is derived from these.</summary>
    public sealed class RoundStats
    {
        public float TotalTime;
        public float OnTargetTime;

        public readonly int[] ThreatsByDirection = new int[DirectionUtil.Count];
        public readonly int[] HitsByDirection = new int[DirectionUtil.Count];

        public int ThreatsSpawned;
        public int Hits;
        public int Misses;
        public int TunnelVisionMisses;
        public int LockedCalls;
        public float ReactionSum;
        public float BestReaction = float.MaxValue;

        public int AlliesSpawned;
        public int AlliesIgnored;
        public int AllyPresses;
        public int WrongSide;
        public int StrayPresses;
        public int MaxComboSteps;

        public int FalseAlarms => AllyPresses + WrongSide + StrayPresses;

        public float TrackingRatio => TotalTime <= 0f ? 0f : OnTargetTime / TotalTime;

        /// <summary>Hits divided by threats that were resolved (hit or missed).</summary>
        public float CalloutRatio
        {
            get
            {
                int resolved = Hits + Misses;
                return resolved == 0 ? 0f : (float)Hits / resolved;
            }
        }

        public float AverageReaction => Hits == 0 ? 0f : ReactionSum / Hits;

        public float DirectionRatio(Direction d)
        {
            int total = ThreatsByDirection[(int)d];
            return total == 0 ? -1f : (float)HitsByDirection[(int)d] / total;
        }

        internal void RecordThreatResolved(Direction d)
        {
            ThreatsByDirection[(int)d]++;
        }

        internal void RecordHit(Direction d, float reaction, bool locked)
        {
            Hits++;
            HitsByDirection[(int)d]++;
            ReactionSum += reaction;
            BestReaction = Math.Min(BestReaction, reaction);
            if (locked)
            {
                LockedCalls++;
            }
        }
    }
}
