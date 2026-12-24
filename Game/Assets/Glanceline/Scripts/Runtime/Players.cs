using System.Collections.Generic;
using Glanceline.Core;
using UnityEngine;

namespace Glanceline
{
    /// <summary>What a player does in one frame: where the reticle is and which direction keys went down.</summary>
    public interface IPlayer
    {
        void Begin(RoundSimulation sim);
        void Sample(RoundSimulation sim, float dt, out Vec2 reticle, out DirectionMask pressed);
    }

    /// <summary>Mouse for aim, WASD or arrow keys for callouts.</summary>
    public sealed class HumanPlayer : IPlayer
    {
        private readonly ArenaView _arena;

        public HumanPlayer(ArenaView arena)
        {
            _arena = arena;
        }

        public void Begin(RoundSimulation sim)
        {
        }

        public void Sample(RoundSimulation sim, float dt, out Vec2 reticle, out DirectionMask pressed)
        {
            reticle = _arena.ScreenToArena(Input.mousePosition);
            pressed = ReadDirections();
        }

        public static DirectionMask ReadDirections()
        {
            var m = DirectionMask.None;
            if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow))
            {
                m |= DirectionMask.North;
            }

            if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow))
            {
                m |= DirectionMask.East;
            }

            if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow))
            {
                m |= DirectionMask.South;
            }

            if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow))
            {
                m |= DirectionMask.West;
            }

            return m;
        }
    }

    /// <summary>
    /// A believable demo player for the attract loop, screenshots and soak tests. It chases the core
    /// with some lag and wobble, reacts to threats after a human-like delay, and sometimes slips.
    /// </summary>
    public sealed class BotPlayer : IPlayer
    {
        private readonly System.Random _rng;
        private readonly float _skill;
        private readonly Dictionary<int, float> _plan = new Dictionary<int, float>();
        private readonly List<int> _stale = new List<int>();
        private Vec2 _reticle;
        private float _wobblePhase;

        /// <param name="seed">Random seed for reaction times and slips.</param>
        /// <param name="skill">0 = clumsy, 1 = near perfect.</param>
        public BotPlayer(int seed, float skill)
        {
            _rng = new System.Random(seed);
            _skill = Mathf.Clamp01(skill);
        }

        public void Begin(RoundSimulation sim)
        {
            _plan.Clear();
            _reticle = new Vec2(sim.CorePosition.x + 0.3f, sim.CorePosition.y - 0.2f);
            _wobblePhase = (float)_rng.NextDouble() * 10f;
        }

        public void Sample(RoundSimulation sim, float dt, out Vec2 reticle, out DirectionMask pressed)
        {
            _wobblePhase += dt;
            float follow = Mathf.Lerp(4f, 14f, _skill);
            float k = 1f - Mathf.Exp(-follow * dt);
            var target = sim.CorePosition;
            float wob = Mathf.Lerp(0.09f, 0.025f, _skill);
            target = new Vec2(target.x + Mathf.Sin(_wobblePhase * 2.3f) * wob, target.y + Mathf.Cos(_wobblePhase * 1.7f) * wob);
            _reticle = new Vec2(_reticle.x + (target.x - _reticle.x) * k, _reticle.y + (target.y - _reticle.y) * k);
            reticle = _reticle;

            pressed = DirectionMask.None;
            foreach (var s in sim.ActiveSignals)
            {
                if (!_plan.TryGetValue(s.Id, out float when))
                {
                    when = Decide(s);
                    _plan[s.Id] = when;
                }

                if (when >= 0f && s.Age >= when)
                {
                    pressed |= s.Direction.ToMask();
                    _plan[s.Id] = -1f;
                }
            }

            if (_plan.Count > 64)
            {
                _stale.Clear();
                foreach (var kv in _plan)
                {
                    if (kv.Value < 0f)
                    {
                        _stale.Add(kv.Key);
                    }
                }

                foreach (int id in _stale)
                {
                    _plan.Remove(id);
                }
            }
        }

        /// <summary>Returns the age at which to press, or -1 to never press.</summary>
        private float Decide(ActiveSignal s)
        {
            double roll = _rng.NextDouble();
            if (s.Kind == SignalKind.Ally)
            {
                return roll < Mathf.Lerp(0.2f, 0.03f, _skill) ? 0.3f + (float)_rng.NextDouble() * 0.3f : -1f;
            }

            float chance = Mathf.Lerp(0.55f, 0.95f, _skill) * (s.Dim ? 0.75f : 1f);
            if (roll > chance)
            {
                return -1f;
            }

            float reaction = Mathf.Lerp(0.55f, 0.3f, _skill) + (float)_rng.NextDouble() * 0.25f;
            return Mathf.Min(reaction, s.Window * 0.92f);
        }
    }
}
