using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Glanceline.Core;

/// <summary>
/// Plays thousands of rounds with three simulated players and prints how they fare, to choose difficulty
/// values before a real crowd is available. The players are models with assumed limits, not measured people:
/// delayed aim with partial prediction, hand noise, slower and noisier aim while answering a signal,
/// skewed reaction times, and signals that go unnoticed more often while aim is under load.
/// </summary>
internal static class Balance
{
    private sealed class Profile
    {
        public string Name;
        public float Delay, Predict, Noise, DualTaskNoise, ReactMean, ReactSpread, Notice, AllySlip, WestLoss;
    }

    private static readonly Profile[] Profiles =
    {
        new Profile { Name = "first-timer", Delay = 0.21f, Predict = 0.45f, Noise = 0.050f, DualTaskNoise = 1.9f, ReactMean = 0.68f, ReactSpread = 0.17f, Notice = 0.80f, AllySlip = 0.20f },
        new Profile { Name = "regular", Delay = 0.17f, Predict = 0.65f, Noise = 0.036f, DualTaskNoise = 1.6f, ReactMean = 0.56f, ReactSpread = 0.12f, Notice = 0.90f, AllySlip = 0.11f },
        new Profile { Name = "strong", Delay = 0.14f, Predict = 0.82f, Noise = 0.026f, DualTaskNoise = 1.35f, ReactMean = 0.47f, ReactSpread = 0.08f, Notice = 0.96f, AllySlip = 0.05f },
        // Same as "regular", but often fails to notice the left edge: the blind-side check should catch this one.
        new Profile { Name = "regular-left-blind", Delay = 0.17f, Predict = 0.65f, Noise = 0.036f, DualTaskNoise = 1.6f, ReactMean = 0.56f, ReactSpread = 0.12f, Notice = 0.90f, AllySlip = 0.11f, WestLoss = 0.55f }
    };

    private const float Dt = 1f / 60f;

    private static AwarenessReport Play(GameConfig cfg, Profile p, int seed, float window, float speed)
    {
        foreach (var ph in cfg.phases) { ph.signalWindow *= window; ph.coreSpeed *= speed; }
        var sim = new RoundSimulation(cfg, seed, 16f / 9f);
        var rng = new Random(seed * 31 + 7);
        double Gauss() => Math.Sqrt(-2 * Math.Log(1 - rng.NextDouble())) * Math.Cos(2 * Math.PI * rng.NextDouble());
        // People differ inside a group as well as between groups.
        float person = (float)Math.Exp(0.18 * Gauss());
        var past = new Queue<Vec2>();
        int lag = Math.Max(1, (int)(p.Delay * person / Dt));
        for (int i = 0; i <= lag; i++) past.Enqueue(sim.CorePosition);
        var plan = new Dictionary<int, float>();
        float nx = 0, ny = 0;
        while (!sim.IsFinished)
        {
            past.Enqueue(sim.CorePosition);
            var old = past.Dequeue();
            var next = past.Peek();
            float vx = (next.x - old.x) / Dt, vy = (next.y - old.y) / Dt;
            var pressed = DirectionMask.None;
            bool busy = false;
            foreach (var s in sim.ActiveSignals)
            {
                if (!plan.TryGetValue(s.Id, out float at))
                {
                    float load = Math.Min(1f, sim.PhaseIndex * 0.07f);
                    bool sees = rng.NextDouble() < (p.Notice - load - (s.Direction == Direction.West ? p.WestLoss : 0f)) * (s.Dim ? 0.8 : 1.0);
                    bool acts = s.Kind == SignalKind.Threat ? sees : rng.NextDouble() < p.AllySlip;
                    at = acts ? p.ReactMean * person + (float)(p.ReactSpread * (0.6 * Gauss() - 0.7 * Math.Log(1 - rng.NextDouble()) - 0.7)) : 99f;
                    plan[s.Id] = Math.Max(0.28f, at);
                }
                if (at < 90f && s.Age > 0.15f) busy = true;
                if (s.Age >= plan[s.Id]) { pressed |= s.Direction.ToMask(); plan[s.Id] = 99f; }
            }
            float sd = p.Noise * person * (busy ? p.DualTaskNoise : 1f);
            const float a = 0.93f; // hand noise drifts instead of jumping
            float kick = sd * (float)Math.Sqrt(1 - a * a);
            nx = a * nx + kick * (float)Gauss();
            ny = a * ny + kick * (float)Gauss();
            float lead = p.Delay * person * p.Predict;
            sim.Step(Dt, new Vec2(old.x + vx * lead + nx, old.y + vy * lead + ny), pressed);
        }
        return AwarenessReport.Build(sim.Stats, sim.Score, sim.Config);
    }

    private static void Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        int rounds = args.Length > 0 ? int.Parse(args[0]) : 2000;
        Console.WriteLine("mode,player,rounds,aim_pct,calls_pct,score_p10,score_median,score_p90,tunnel,false_alarms,hawk,laser,scanner,warming,blind_side_pct,blind_left_pct");
        foreach (var mode in new[] { ("easy", 1.3f, 0.8f), ("standard", 1f, 1f), ("pro", 0.85f, 1.15f) })
        {
            foreach (var p in Profiles)
            {
                var r = Enumerable.Range(1, rounds).AsParallel()
                    .Select(i => Play(GameConfig.CreateDefault().Sanitize(), p, i, mode.Item2, mode.Item3)).ToList();
                var sc = r.Select(x => x.Score).OrderBy(x => x).ToList();
                string Share(Archetype a) => (100.0 * r.Count(x => x.Archetype == a) / rounds).ToString("0");
                Console.WriteLine(string.Join(",", mode.Item1, p.Name, rounds, (100 * r.Average(x => x.TrackingRatio)).ToString("0"),
                    (100 * r.Average(x => x.CalloutRatio)).ToString("0"), sc[rounds / 10], sc[rounds / 2], sc[rounds * 9 / 10],
                    r.Average(x => x.TunnelVisionMisses).ToString("0.0"), r.Average(x => x.FalseAlarms).ToString("0.0"),
                    Share(Archetype.HawkEye), Share(Archetype.LaserFocus), Share(Archetype.Scanner), Share(Archetype.WarmingUp),
                    (100.0 * r.Count(x => x.BlindSide.HasValue) / rounds).ToString("0"),
                    (100.0 * r.Count(x => x.BlindSide == Direction.West) / rounds).ToString("0")));
            }
        }
    }
}
