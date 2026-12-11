using System;

namespace Glanceline.Core
{
    /// <summary>The four screen edges a signal can appear on.</summary>
    public enum Direction
    {
        North = 0,
        East = 1,
        South = 2,
        West = 3
    }

    [Flags]
    public enum DirectionMask
    {
        None = 0,
        North = 1 << 0,
        East = 1 << 1,
        South = 1 << 2,
        West = 1 << 3
    }

    public enum SignalKind
    {
        /// <summary>Warm, spiky marker. Call it out with the matching direction key.</summary>
        Threat = 0,

        /// <summary>Cool, round marker. Do not press anything.</summary>
        Ally = 1
    }

    public enum Archetype
    {
        WarmingUp = 0,
        LaserFocus = 1,
        Scanner = 2,
        HawkEye = 3
    }

    public static class DirectionUtil
    {
        public const int Count = 4;

        public static readonly Direction[] All = { Direction.North, Direction.East, Direction.South, Direction.West };

        public static DirectionMask ToMask(this Direction d) => (DirectionMask)(1 << (int)d);

        public static bool Has(this DirectionMask mask, Direction d) => (mask & d.ToMask()) != 0;

        /// <summary>Unit vector pointing from the centre towards the edge.</summary>
        public static Vec2 Outward(this Direction d)
        {
            switch (d)
            {
                case Direction.North: return new Vec2(0f, 1f);
                case Direction.East: return new Vec2(1f, 0f);
                case Direction.South: return new Vec2(0f, -1f);
                default: return new Vec2(-1f, 0f);
            }
        }

        /// <summary>Plain-language side name used in reports.</summary>
        public static string SideName(this Direction d)
        {
            switch (d)
            {
                case Direction.North: return "TOP";
                case Direction.East: return "RIGHT";
                case Direction.South: return "BOTTOM";
                default: return "LEFT";
            }
        }

        public static string ArchetypeTitle(this Archetype a)
        {
            switch (a)
            {
                case Archetype.HawkEye: return "HAWK EYE";
                case Archetype.LaserFocus: return "LASER FOCUS";
                case Archetype.Scanner: return "SCANNER";
                default: return "WARMING UP";
            }
        }
    }
}
