using System;
using System.Collections.Generic;
using Glanceline.Core;
using NUnit.Framework;

namespace Glanceline.Tests
{
    public class SimulationTests
    {
        private const float Dt = 1f / 60f;
        private const float Aspect = 16f / 9f;

        private static GameConfig Cfg() => GameConfig.CreateDefault().Sanitize();

        /// <summary>Plays a full round with a scripted player and returns the finished simulation.</summary>
        private static RoundSimulation Play(int seed, bool track, float reactAfter, bool pressThreats,
            bool pressAllies = false, List<RoundEvent> events = null)
        {
            var sim = new RoundSimulation(Cfg(), seed, Aspect);
            var far = new Vec2(5f, 5f);
            int guard = 0;
            while (!sim.IsFinished && guard++ < 100000)
            {
                var pressed = DirectionMask.None;
                foreach (var s in sim.ActiveSignals)
                {
                    if (s.Age < reactAfter)
                    {
                        continue;
                    }

                    if ((s.Kind == SignalKind.Threat && pressThreats) || (s.Kind == SignalKind.Ally && pressAllies))
                    {
                        pressed |= s.Direction.ToMask();
                    }
                }

                sim.Step(Dt, track ? sim.CorePosition : far, pressed);
                events?.AddRange(Drain(sim));
            }

            return sim;
        }

        private static List<RoundEvent> Drain(RoundSimulation sim)
        {
            var list = new List<RoundEvent>();
            sim.DrainEvents(list);
            return list;
        }

        [Test]
        public void SameSeedAndInputs_ReplayIdentically()
        {
            var a = Play(1234, true, 0.3f, true);
            var b = Play(1234, true, 0.3f, true);
            Assert.AreEqual(a.Score, b.Score);
            Assert.AreEqual(a.Stats.Hits, b.Stats.Hits);
            Assert.AreEqual(a.Stats.ThreatsSpawned, b.Stats.ThreatsSpawned);
        }

        [Test]
        public void DifferentSeeds_ProduceDifferentRounds()
        {
            var a = Play(1, true, 0.3f, true);
            var b = Play(2, true, 0.3f, true);
            Assert.AreNotEqual(a.Score, b.Score);
        }

        [Test]
        public void PerfectPlayer_IsHawkEye()
        {
            var sim = Play(42, true, 0.25f, true);
            var report = AwarenessReport.Build(sim.Stats, sim.Score, sim.Config);
            Assert.That(report.TrackingRatio, Is.GreaterThan(0.95f));
            Assert.AreEqual(1f, report.CalloutRatio, 1e-4f);
            Assert.AreEqual(0, report.FalseAlarms);
            Assert.AreEqual(Archetype.HawkEye, report.Archetype);
            Assert.That(sim.Stats.Hits, Is.GreaterThan(20), "a 75 s round should offer plenty of threats");
            Assert.AreEqual(sim.Stats.Hits, sim.Stats.LockedCalls);
        }

        [Test]
        public void AimOnlyPlayer_IsLaserFocus_AndEveryMissIsTunnelVision()
        {
            var sim = Play(7, true, 0f, false);
            var report = AwarenessReport.Build(sim.Stats, sim.Score, sim.Config);
            Assert.AreEqual(0, sim.Stats.Hits);
            Assert.That(sim.Stats.Misses, Is.GreaterThan(0));
            Assert.AreEqual(sim.Stats.Misses, sim.Stats.TunnelVisionMisses);
            Assert.AreEqual(Archetype.LaserFocus, report.Archetype);
            StringAssert.Contains("tunnel vision", report.CoachNote);
        }

        [Test]
        public void EyesOnlyPlayer_IsScanner()
        {
            var sim = Play(7, false, 0.3f, true);
            var report = AwarenessReport.Build(sim.Stats, sim.Score, sim.Config);
            Assert.AreEqual(0f, report.TrackingRatio, 1e-4f);
            Assert.AreEqual(0, sim.Stats.LockedCalls);
            Assert.AreEqual(Archetype.Scanner, report.Archetype);
        }

        [Test]
        public void IdlePlayer_IsWarmingUp_WithNoTunnelVision()
        {
            var sim = Play(9, false, 0f, false);
            var report = AwarenessReport.Build(sim.Stats, sim.Score, sim.Config);
            Assert.AreEqual(0, sim.Stats.Hits);
            Assert.AreEqual(0, sim.Stats.TunnelVisionMisses);
            Assert.AreEqual(Archetype.WarmingUp, report.Archetype);
        }

        [Test]
        public void LockedCalls_ScoreMoreThanUnlockedCalls()
        {
            var locked = Play(21, true, 0.3f, true);
            var unlocked = Play(21, false, 0.3f, true);
            Assert.That(locked.Score, Is.GreaterThan(unlocked.Score));
        }

        [Test]
        public void PressingAllies_IsPenalized()
        {
            var careful = Play(5, true, 0.3f, true);
            var trigger = Play(5, true, 0.3f, true, pressAllies: true);
            Assert.That(trigger.Stats.AllyPresses, Is.GreaterThan(0));
            Assert.That(trigger.Score, Is.LessThan(careful.Score));
        }

        [Test]
        public void StrayPress_NeverDropsScoreBelowZero()
        {
            var sim = new RoundSimulation(Cfg(), 3, Aspect);
            sim.Step(Dt, new Vec2(5f, 5f), DirectionMask.North | DirectionMask.South);
            Assert.AreEqual(0, sim.Score);
            Assert.AreEqual(2, sim.Stats.StrayPresses);
        }

        [Test]
        public void Round_EndsOnTime_WithOneFinishedEvent_AndNoSignalsLeft()
        {
            var events = new List<RoundEvent>();
            var sim = Play(11, true, 0.3f, true, events: events);
            Assert.IsTrue(sim.IsFinished);
            Assert.AreEqual(sim.Config.roundSeconds, sim.Elapsed, 1e-3f);
            Assert.AreEqual(0, sim.ActiveSignals.Count);
            Assert.AreEqual(1, events.FindAll(e => e.Type == RoundEventType.Finished).Count);
        }

        [Test]
        public void AllThreePhases_AreEntered_InOrder()
        {
            var events = new List<RoundEvent>();
            Play(13, true, 0.3f, true, events: events);
            var phases = events.FindAll(e => e.Type == RoundEventType.PhaseChanged).ConvertAll(e => e.PhaseIndex);
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, phases);
        }

        [Test]
        public void NeverTwoSignalsOnTheSameEdge_AndRunsOfOneEdgeAreCapped()
        {
            var cfg = Cfg();
            for (int seed = 0; seed < 20; seed++)
            {
                var sim = new RoundSimulation(cfg, seed, Aspect);
                var events = new List<RoundEvent>();
                Direction last = Direction.North;
                int run = 0;
                while (!sim.IsFinished)
                {
                    sim.Step(Dt, sim.CorePosition, DirectionMask.None);
                    var seen = new HashSet<Direction>();
                    foreach (var s in sim.ActiveSignals)
                    {
                        Assert.IsTrue(seen.Add(s.Direction), "two signals on one edge (seed " + seed + ")");
                    }

                    events.Clear();
                    sim.DrainEvents(events);
                    foreach (var e in events)
                    {
                        if (e.Type != RoundEventType.SignalSpawned)
                        {
                            continue;
                        }

                        run = e.Direction == last ? run + 1 : 1;
                        last = e.Direction;
                        Assert.LessOrEqual(run, cfg.maxSameDirectionInARow, "seed " + seed);
                    }
                }
            }
        }

        [Test]
        public void SecondBySecondStrip_AddsUpToTheTotals()
        {
            var sim = Play(42, true, 0.25f, true);
            var stats = sim.Stats;
            Assert.AreEqual((int)Math.Ceiling(sim.Config.roundSeconds), stats.SecondsRecorded);
            float sum = 0f;
            for (int i = 0; i < stats.SecondsRecorded; i++)
            {
                Assert.That(stats.TrackingInSecond(i), Is.InRange(0f, 1f));
                sum += stats.TrackingInSecond(i);
            }

            Assert.AreEqual(stats.TrackingRatio, sum / stats.SecondsRecorded, 0.02f);
            Assert.AreEqual(0f, stats.TrackingInSecond(-1));
            Assert.AreEqual(0f, stats.TrackingInSecond(stats.SecondsRecorded));
        }

        [Test]
        public void Marks_MatchTheCounters_AndAreInTimeOrder()
        {
            var caller = Play(5, true, 0.3f, true, pressAllies: true).Stats;
            Assert.AreEqual(caller.Hits, Count(caller, RunMarkKind.Hit));
            Assert.AreEqual(caller.FalseAlarms, Count(caller, RunMarkKind.FalseAlarm));
            Assert.That(caller.FalseAlarms, Is.GreaterThan(0));

            var aimOnly = Play(7, true, 0f, false).Stats;
            Assert.AreEqual(aimOnly.TunnelVisionMisses, Count(aimOnly, RunMarkKind.TunnelVision));
            Assert.AreEqual(0, Count(aimOnly, RunMarkKind.Miss));

            var idle = Play(9, false, 0f, false).Stats;
            Assert.AreEqual(idle.Misses, Count(idle, RunMarkKind.Miss));

            float last = 0f;
            foreach (var m in caller.Marks)
            {
                Assert.GreaterOrEqual(m.Time, last);
                last = m.Time;
            }
        }

        private static int Count(RoundStats stats, RunMarkKind kind)
        {
            int n = 0;
            foreach (var m in stats.Marks)
            {
                n += m.Kind == kind ? 1 : 0;
            }

            return n;
        }

        [Test]
        public void HugeFrameHitch_IsClampedToOneTenthSecond()
        {
            var sim = new RoundSimulation(Cfg(), 1, Aspect);
            sim.Step(5f, Vec2.Zero, DirectionMask.None);
            Assert.AreEqual(0.1f, sim.Elapsed, 1e-5f);
        }

        [Test]
        public void SignalsSitOnTheInsetEdges()
        {
            var cfg = Cfg();
            var sim = Play(17, true, 0.3f, true);
            Assert.AreEqual(cfg.edgeInsetY, sim.EdgePoint(Direction.North, 0f).y, 1e-5f);
            Assert.AreEqual(-cfg.edgeInsetY, sim.EdgePoint(Direction.South, 0.5f).y, 1e-5f);
            Assert.AreEqual(Aspect * cfg.edgeInsetX, sim.EdgePoint(Direction.East, 0f).x, 1e-4f);
            Assert.AreEqual(-Aspect * cfg.edgeInsetX, sim.EdgePoint(Direction.West, 0f).x, 1e-4f);
        }
    }
}
