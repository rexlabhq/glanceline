using System;
using System.Collections.Generic;

namespace Glanceline.Core
{
    /// <summary>What happened at one moment of a round, for the second-by-second strip on the report.</summary>
    public enum RunMarkKind
    {
        Hit,
        Miss,
        TunnelVision,
        FalseAlarm
    }

    public readonly struct RunMark
    {
        public RunMark(RunMarkKind kind, float time, Direction direction)
        {
            Kind = kind;
            Time = time;
            Direction = direction;
        }

        public RunMarkKind Kind { get; }
        public float Time { get; }
        public Direction Direction { get; }
    }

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

        private readonly List<float> _secondTotal = new List<float>(96);
        private readonly List<float> _secondOnTarget = new List<float>(96);
        private readonly List<RunMark> _marks = new List<RunMark>(64);

        /// <summary>Hits, misses and false alarms in the order they happened.</summary>
        public IReadOnlyList<RunMark> Marks => _marks;

        /// <summary>Number of whole or started seconds recorded so far.</summary>
        public int SecondsRecorded => _secondTotal.Count;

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

        /// <summary>Share of the given second (0-based) spent with the ring on the core.</summary>
        public float TrackingInSecond(int second)
        {
            if (second < 0 || second >= _secondTotal.Count || _secondTotal[second] <= 0f)
            {
                return 0f;
            }

            return Math.Min(1f, _secondOnTarget[second] / _secondTotal[second]);
        }

        /// <param name="start">Round time at the start of the step.</param>
        /// <param name="dt">Length of the step in seconds.</param>
        /// <param name="onTarget">Whether the ring was on the core during the step.</param>
        internal void RecordTime(float start, float dt, bool onTarget)
        {
            TotalTime += dt;
            if (onTarget)
            {
                OnTargetTime += dt;
            }

            int second = Math.Max(0, (int)start);
            while (_secondTotal.Count <= second)
            {
                _secondTotal.Add(0f);
                _secondOnTarget.Add(0f);
            }

            _secondTotal[second] += dt;
            if (onTarget)
            {
                _secondOnTarget[second] += dt;
            }
        }

        internal void RecordMark(RunMarkKind kind, float time, Direction direction)
        {
            _marks.Add(new RunMark(kind, time, direction));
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
