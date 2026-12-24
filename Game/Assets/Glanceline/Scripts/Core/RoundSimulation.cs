using System;
using System.Collections.Generic;

namespace Glanceline.Core
{
    /// <summary>
    /// The whole game rule set for one round, independent of rendering and input devices.
    /// Feed it a time step, the reticle position and the direction keys pressed this frame;
    /// read back the state and drain the events. Deterministic for a given seed and input.
    /// </summary>
    public sealed class RoundSimulation
    {
        private const float MaxStep = 0.1f;

        private readonly GameConfig _cfg;
        private readonly Random _rng;
        private readonly CoreMotion _motion;
        private readonly List<ActiveSignal> _active = new List<ActiveSignal>(8);
        private readonly List<RoundEvent> _events = new List<RoundEvent>(32);
        private readonly RoundStats _stats = new RoundStats();
        private readonly float _halfWidth;

        private float _elapsed;
        private float _nextSpawn;
        private int _phaseIndex = -1;
        private int _nextSignalId = 1;
        private float _score;
        private int _comboSteps;
        private bool _onTarget;
        private Direction _lastDirection;
        private int _sameDirectionRun;
        private bool _finished;

        /// <param name="config">Sanitized configuration.</param>
        /// <param name="seed">Random seed; the same seed and inputs replay the same round.</param>
        /// <param name="aspect">Screen width divided by height. The arena half-height is 1.</param>
        public RoundSimulation(GameConfig config, int seed, float aspect)
        {
            _cfg = config ?? throw new ArgumentNullException(nameof(config));
            _rng = new Random(seed);
            _halfWidth = Math.Max(1f, aspect);
            _motion = new CoreMotion(_rng, _cfg.motionAmplitudeX, _cfg.motionAmplitudeY);
            _nextSpawn = _cfg.firstSignalDelay;
            Seed = seed;
            CorePosition = _motion.Position;
            UpdatePhase();
        }

        public int Seed { get; }
        public GameConfig Config => _cfg;
        public float Elapsed => _elapsed;
        public float Remaining => Math.Max(0f, _cfg.roundSeconds - _elapsed);
        public bool IsFinished => _finished;
        public int PhaseIndex => _phaseIndex;
        public PhaseConfig Phase => _cfg.phases[_phaseIndex];
        public Vec2 CorePosition { get; private set; }
        public bool OnTarget => _onTarget;
        public int Score => (int)_score;
        public int ComboSteps => _comboSteps;
        public float Multiplier => 1f + Math.Min(_comboSteps, _cfg.comboMaxSteps) * _cfg.comboStep;
        public IReadOnlyList<ActiveSignal> ActiveSignals => _active;
        public RoundStats Stats => _stats;
        public float HalfWidth => _halfWidth;

        /// <summary>Moves events raised since the last call into <paramref name="into"/>.</summary>
        public void DrainEvents(List<RoundEvent> into)
        {
            into.AddRange(_events);
            _events.Clear();
        }

        public void Step(float dt, Vec2 reticle, DirectionMask pressed)
        {
            if (_finished)
            {
                return;
            }

            if (dt < 0f || float.IsNaN(dt))
            {
                dt = 0f;
            }

            if (dt > MaxStep)
            {
                dt = MaxStep;
            }

            _elapsed += dt;
            UpdatePhase();

            _motion.Advance(dt * Phase.coreSpeed);
            CorePosition = _motion.Position;

            bool wasOnTarget = _onTarget;
            _onTarget = Vec2.Distance(reticle, CorePosition) <= _cfg.lockRadius;
            if (_onTarget != wasOnTarget)
            {
                Raise(new RoundEvent { Type = _onTarget ? RoundEventType.LockGained : RoundEventType.LockLost, Position = CorePosition });
            }

            _stats.RecordTime(_elapsed - dt, dt, _onTarget);
            if (_onTarget)
            {
                _score += _cfg.trackingPointsPerSecond * dt * Multiplier;
            }

            foreach (var s in _active)
            {
                s.Age += dt;
                if (_onTarget)
                {
                    s.OnTargetTime += dt;
                }
            }

            if (pressed != DirectionMask.None)
            {
                foreach (var d in DirectionUtil.All)
                {
                    if (pressed.Has(d))
                    {
                        HandlePress(d);
                    }
                }
            }

            ExpireSignals();

            if (_elapsed >= _cfg.roundSeconds)
            {
                Finish();
                return;
            }

            while (_elapsed >= _nextSpawn)
            {
                if (_elapsed + Phase.signalWindow > _cfg.roundSeconds)
                {
                    _nextSpawn = float.MaxValue;
                    break;
                }

                Spawn();
                _nextSpawn += Lerp(Phase.spawnIntervalMin, Phase.spawnIntervalMax, (float)_rng.NextDouble());
            }
        }

        private void UpdatePhase()
        {
            _cfg.PhaseAt(_elapsed, out int index);
            if (index != _phaseIndex)
            {
                _phaseIndex = index;
                Raise(new RoundEvent { Type = RoundEventType.PhaseChanged, PhaseIndex = index });
            }
        }

        private void HandlePress(Direction d)
        {
            var threat = FindActive(d, SignalKind.Threat);
            if (threat != null)
            {
                float reaction = threat.Age;
                float speed = 1f - Clamp01(reaction / threat.Window);
                float points = _cfg.calloutBase + _cfg.calloutSpeedBonus * speed;
                if (_onTarget)
                {
                    points *= 1f + _cfg.lockedCallBonus;
                }

                points *= Multiplier;
                _score += points;
                _comboSteps++;
                _stats.MaxComboSteps = Math.Max(_stats.MaxComboSteps, _comboSteps);
                _stats.RecordThreatResolved(d);
                _stats.RecordHit(d, reaction, _onTarget);
                _stats.RecordMark(RunMarkKind.Hit, _elapsed, d);
                _active.Remove(threat);
                Raise(new RoundEvent
                {
                    Type = RoundEventType.CalloutHit, SignalId = threat.Id, Direction = d, Kind = threat.Kind,
                    Dim = threat.Dim, Position = threat.Position, Points = (int)points, ReactionSeconds = reaction,
                    Locked = _onTarget, ComboSteps = _comboSteps
                });
                return;
            }

            var ally = FindActive(d, SignalKind.Ally);
            if (ally != null)
            {
                Penalize(_cfg.allyPressPenalty);
                _stats.AllyPresses++;
                _stats.RecordMark(RunMarkKind.FalseAlarm, _elapsed, d);
                _active.Remove(ally);
                Raise(new RoundEvent
                {
                    Type = RoundEventType.AllyPressed, SignalId = ally.Id, Direction = d, Kind = ally.Kind,
                    Position = ally.Position, Points = -_cfg.allyPressPenalty
                });
                return;
            }

            bool anyThreat = false;
            foreach (var s in _active)
            {
                if (s.Kind == SignalKind.Threat)
                {
                    anyThreat = true;
                    break;
                }
            }

            if (anyThreat)
            {
                Penalize(_cfg.wrongSidePenalty);
                _stats.WrongSide++;
                _stats.RecordMark(RunMarkKind.FalseAlarm, _elapsed, d);
                Raise(new RoundEvent
                {
                    Type = RoundEventType.WrongSide, Direction = d, Position = EdgePoint(d, 0f) * 0.6f,
                    Points = -_cfg.wrongSidePenalty
                });
            }
            else
            {
                Penalize(_cfg.strayPressPenalty);
                _stats.StrayPresses++;
                _stats.RecordMark(RunMarkKind.FalseAlarm, _elapsed, d);
                Raise(new RoundEvent
                {
                    Type = RoundEventType.StrayPress, Direction = d, Position = EdgePoint(d, 0f) * 0.6f,
                    Points = -_cfg.strayPressPenalty
                });
            }
        }

        private void Penalize(int amount)
        {
            _score = Math.Max(0f, _score - amount);
            _comboSteps = 0;
        }

        private void ExpireSignals()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                var s = _active[i];
                if (s.Age < s.Window)
                {
                    continue;
                }

                _active.RemoveAt(i);
                if (s.Kind == SignalKind.Threat)
                {
                    bool tunnel = s.Age > 0f && s.OnTargetTime / s.Age >= _cfg.tunnelVisionThreshold;
                    _comboSteps = 0;
                    _stats.Misses++;
                    _stats.RecordMark(tunnel ? RunMarkKind.TunnelVision : RunMarkKind.Miss, _elapsed, s.Direction);
                    _stats.RecordThreatResolved(s.Direction);
                    if (tunnel)
                    {
                        _stats.TunnelVisionMisses++;
                    }

                    Raise(new RoundEvent
                    {
                        Type = RoundEventType.ThreatMissed, SignalId = s.Id, Direction = s.Direction, Kind = s.Kind,
                        Dim = s.Dim, Position = s.Position, TunnelVision = tunnel
                    });
                }
                else
                {
                    float points = _cfg.allyIgnoredPoints * Multiplier;
                    _score += points;
                    _stats.AlliesIgnored++;
                    Raise(new RoundEvent
                    {
                        Type = RoundEventType.AllyIgnored, SignalId = s.Id, Direction = s.Direction, Kind = s.Kind,
                        Position = s.Position, Points = (int)points
                    });
                }
            }
        }

        private void Spawn()
        {
            var phase = Phase;
            bool isDouble = _rng.NextDouble() < phase.doubleChance;
            int count = isDouble ? 2 : 1;
            bool threatPlaced = false;
            for (int i = 0; i < count; i++)
            {
                if (!TryPickDirection(out var d))
                {
                    return;
                }

                SignalKind kind;
                if (isDouble)
                {
                    // A double always contains at least one threat.
                    kind = !threatPlaced || _rng.NextDouble() < 0.5 ? SignalKind.Threat : SignalKind.Ally;
                }
                else
                {
                    kind = _rng.NextDouble() < phase.allyChance ? SignalKind.Ally : SignalKind.Threat;
                }

                if (kind == SignalKind.Threat)
                {
                    threatPlaced = true;
                }

                float offset = ((float)_rng.NextDouble() * 2f - 1f) * _cfg.edgeSpread;
                var s = new ActiveSignal
                {
                    Id = _nextSignalId++,
                    Direction = d,
                    Kind = kind,
                    Dim = kind == SignalKind.Threat && _rng.NextDouble() < phase.dimChance,
                    Position = EdgePoint(d, offset),
                    Window = phase.signalWindow,
                    SpawnTime = _elapsed,
                    EdgeHint = phase.edgeHints
                };
                _active.Add(s);
                if (kind == SignalKind.Threat)
                {
                    _stats.ThreatsSpawned++;
                }
                else
                {
                    _stats.AlliesSpawned++;
                }

                Raise(new RoundEvent
                {
                    Type = RoundEventType.SignalSpawned, SignalId = s.Id, Direction = d, Kind = kind, Dim = s.Dim,
                    Position = s.Position
                });
            }
        }

        private bool TryPickDirection(out Direction picked)
        {
            Span<Direction> free = stackalloc Direction[DirectionUtil.Count];
            int n = 0;
            foreach (var d in DirectionUtil.All)
            {
                if (IsOccupied(d))
                {
                    continue;
                }

                if (_sameDirectionRun >= _cfg.maxSameDirectionInARow && d == _lastDirection)
                {
                    continue;
                }

                free[n++] = d;
            }

            if (n == 0)
            {
                picked = Direction.North;
                return false;
            }

            picked = free[_rng.Next(n)];
            _sameDirectionRun = picked == _lastDirection ? _sameDirectionRun + 1 : 1;
            _lastDirection = picked;
            return true;
        }

        private bool IsOccupied(Direction d)
        {
            foreach (var s in _active)
            {
                if (s.Direction == d)
                {
                    return true;
                }
            }

            return false;
        }

        private ActiveSignal FindActive(Direction d, SignalKind kind)
        {
            ActiveSignal best = null;
            foreach (var s in _active)
            {
                if (s.Direction == d && s.Kind == kind && (best == null || s.SpawnTime < best.SpawnTime))
                {
                    best = s;
                }
            }

            return best;
        }

        /// <summary>Point on the inset screen edge; offset runs along the edge in [-1, 1].</summary>
        public Vec2 EdgePoint(Direction d, float offset)
        {
            switch (d)
            {
                case Direction.North: return new Vec2(offset * _halfWidth, _cfg.edgeInsetY);
                case Direction.South: return new Vec2(offset * _halfWidth, -_cfg.edgeInsetY);
                case Direction.East: return new Vec2(_halfWidth * _cfg.edgeInsetX, offset);
                default: return new Vec2(-_halfWidth * _cfg.edgeInsetX, offset);
            }
        }

        private void Finish()
        {
            _finished = true;
            _elapsed = _cfg.roundSeconds;
            // Signals still on screen at the buzzer are not counted either way.
            _active.Clear();
            Raise(new RoundEvent { Type = RoundEventType.Finished, Points = Score });
        }

        private void Raise(RoundEvent e)
        {
            e.PhaseIndex = _phaseIndex;
            _events.Add(e);
        }

        private static float Lerp(float a, float b, float t) => a + (b - a) * t;

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
