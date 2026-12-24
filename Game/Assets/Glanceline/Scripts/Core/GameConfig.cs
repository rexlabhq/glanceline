using System;

namespace Glanceline.Core
{
    /// <summary>
    /// One difficulty phase of a round. Phases are entered by elapsed time.
    /// Field names are lowerCamelCase so the JSON file operators edit stays readable.
    /// </summary>
    [Serializable]
    public sealed class PhaseConfig
    {
        public string name = "PHASE";
        public float startSeconds;
        public float signalWindow = 1.2f;
        public float spawnIntervalMin = 2f;
        public float spawnIntervalMax = 2.6f;
        public float allyChance;
        public float dimChance;
        public float doubleChance;
        public float coreSpeed = 1f;
        public bool edgeHints = true;

        public PhaseConfig Clone() => (PhaseConfig)MemberwiseClone();
    }

    /// <summary>
    /// Every tunable number of the game. Loaded from StreamingAssets/glanceline.json when present,
    /// so a booth operator can change difficulty or the event name without rebuilding.
    /// Units: positions are in "arena units" where the screen half-height is 1.
    /// </summary>
    [Serializable]
    public sealed class GameConfig
    {
        // Round
        public float roundSeconds = 75f;
        public float countdownSeconds = 3f;
        public float firstSignalDelay = 1.6f;
        public PhaseConfig[] phases;

        // Core target and tracking
        public float coreRadius = 0.055f;
        public float lockRadius = 0.095f;
        public float motionAmplitudeX = 0.46f;
        public float motionAmplitudeY = 0.30f;

        // Signal placement
        public float edgeInsetY = 0.84f;
        public float edgeInsetX = 0.90f;
        public float edgeSpread = 0.45f;
        public int maxSameDirectionInARow = 2;

        // Scoring
        public float trackingPointsPerSecond = 60f;
        public int calloutBase = 200;
        public int calloutSpeedBonus = 300;
        public float lockedCallBonus = 0.5f;
        public int allyIgnoredPoints = 50;
        public int wrongSidePenalty = 100;
        public int allyPressPenalty = 100;
        public int strayPressPenalty = 30;
        public float comboStep = 0.25f;
        public int comboMaxSteps = 8;
        public float tunnelVisionThreshold = 0.8f;

        // Report thresholds
        public float goodTrackingRatio = 0.75f;
        public float goodCalloutRatio = 0.80f;

        // Booth flow
        public float idleResetSeconds = 20f;
        public float resultsSeconds = 14f;
        public float initialsSeconds = 20f;
        public float leaderboardHoldSeconds = 6f;
        public string eventName = "";
        public string benchmarkLabel = "HOUSE";
        public int benchmarkScore;
        public string[] extraBlockedInitials;

        public static GameConfig CreateDefault()
        {
            var c = new GameConfig();
            c.phases = DefaultPhases();
            return c;
        }

        public static PhaseConfig[] DefaultPhases()
        {
            return new[]
            {
                new PhaseConfig
                {
                    name = "WARMUP", startSeconds = 0f, signalWindow = 1.35f,
                    spawnIntervalMin = 2.1f, spawnIntervalMax = 2.7f,
                    allyChance = 0f, dimChance = 0f, doubleChance = 0f,
                    coreSpeed = 1f, edgeHints = true
                },
                new PhaseConfig
                {
                    name = "PRESSURE", startSeconds = 20f, signalWindow = 1.05f,
                    spawnIntervalMin = 1.55f, spawnIntervalMax = 2.1f,
                    allyChance = 0.3f, dimChance = 0f, doubleChance = 0f,
                    coreSpeed = 1.35f, edgeHints = true
                },
                new PhaseConfig
                {
                    name = "OVERTIME", startSeconds = 50f, signalWindow = 0.85f,
                    spawnIntervalMin = 1.2f, spawnIntervalMax = 1.7f,
                    allyChance = 0.3f, dimChance = 0.25f, doubleChance = 0.15f,
                    coreSpeed = 1.7f, edgeHints = false
                }
            };
        }

        /// <summary>Repairs values a hand-edited JSON file could break. Returns this for chaining.</summary>
        public GameConfig Sanitize()
        {
            roundSeconds = Clamp(roundSeconds, 15f, 300f);
            countdownSeconds = Clamp(countdownSeconds, 0f, 10f);
            firstSignalDelay = Clamp(firstSignalDelay, 0.2f, 10f);
            if (phases == null || phases.Length == 0)
            {
                phases = DefaultPhases();
            }

            Array.Sort(phases, (a, b) => a.startSeconds.CompareTo(b.startSeconds));
            phases[0].startSeconds = 0f;
            foreach (var p in phases)
            {
                p.signalWindow = Clamp(p.signalWindow, 0.3f, 5f);
                p.spawnIntervalMin = Clamp(p.spawnIntervalMin, 0.4f, 10f);
                p.spawnIntervalMax = Clamp(p.spawnIntervalMax, p.spawnIntervalMin, 12f);
                p.allyChance = Clamp(p.allyChance, 0f, 0.9f);
                p.dimChance = Clamp(p.dimChance, 0f, 1f);
                p.doubleChance = Clamp(p.doubleChance, 0f, 1f);
                p.coreSpeed = Clamp(p.coreSpeed, 0.1f, 5f);
                if (string.IsNullOrEmpty(p.name))
                {
                    p.name = "PHASE";
                }
            }

            coreRadius = Clamp(coreRadius, 0.01f, 0.3f);
            lockRadius = Clamp(lockRadius, coreRadius, 0.5f);
            maxSameDirectionInARow = Math.Max(1, maxSameDirectionInARow);
            comboMaxSteps = Math.Max(0, comboMaxSteps);
            tunnelVisionThreshold = Clamp(tunnelVisionThreshold, 0f, 1f);
            idleResetSeconds = Clamp(idleResetSeconds, 5f, 600f);
            resultsSeconds = Clamp(resultsSeconds, 3f, 120f);
            initialsSeconds = Clamp(initialsSeconds, 5f, 120f);
            leaderboardHoldSeconds = Clamp(leaderboardHoldSeconds, 1f, 60f);
            if (eventName == null)
            {
                eventName = "";
            }

            if (benchmarkLabel == null)
            {
                benchmarkLabel = "";
            }

            return this;
        }

        public PhaseConfig PhaseAt(float elapsed, out int index)
        {
            index = 0;
            for (int i = 1; i < phases.Length; i++)
            {
                if (elapsed >= phases[i].startSeconds)
                {
                    index = i;
                }
            }

            return phases[index];
        }

        private static float Clamp(float v, float min, float max)
        {
            if (float.IsNaN(v))
            {
                return min;
            }

            return v < min ? min : v > max ? max : v;
        }
    }
}
