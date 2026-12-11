namespace Glanceline.Core
{
    /// <summary>A marker currently visible on one screen edge.</summary>
    public sealed class ActiveSignal
    {
        public int Id;
        public Direction Direction;
        public SignalKind Kind;
        public bool Dim;
        public Vec2 Position;
        public float Window;
        public float SpawnTime;
        public float Age;
        public float OnTargetTime;
        public bool EdgeHint;

        /// <summary>0 at spawn, 1 when the window closes.</summary>
        public float Progress => Window <= 0f ? 1f : Age / Window;
    }

    public enum RoundEventType
    {
        PhaseChanged,
        SignalSpawned,
        CalloutHit,
        ThreatMissed,
        WrongSide,
        AllyPressed,
        StrayPress,
        AllyIgnored,
        LockGained,
        LockLost,
        Finished
    }

    /// <summary>Something the presentation layer should react to (sound, particles, popup text).</summary>
    public struct RoundEvent
    {
        public RoundEventType Type;
        public int SignalId;
        public Direction Direction;
        public SignalKind Kind;
        public bool Dim;
        public Vec2 Position;
        public int Points;
        public float ReactionSeconds;
        public bool Locked;
        public bool TunnelVision;
        public int PhaseIndex;
        public int ComboSteps;
    }
}
