using System;
using System.Collections.Generic;
using Glanceline.Core;
using NUnit.Framework;

namespace Glanceline.Tests
{
    public class DataTests
    {
        private static LeaderboardEntry E(string ini, int score, string day, long t = 0) =>
            new LeaderboardEntry { initials = ini, score = score, localDate = day, unixSeconds = t };

        [Test]
        public void Leaderboard_RanksWithinTheDay_AndTiesGoToTheEarlierRun()
        {
            var lb = new Leaderboard(new LeaderboardData());
            Assert.AreEqual(1, lb.Add(E("AAA", 500, "2027-01-10", 1)));
            Assert.AreEqual(1, lb.Add(E("BBB", 900, "2027-01-10", 2)));
            Assert.AreEqual(3, lb.Add(E("CCC", 500, "2027-01-10", 3)));
            Assert.AreEqual(1, lb.Add(E("DDD", 100, "2027-01-11", 4)));

            var top = lb.TopForDay("2027-01-10", 10);
            CollectionAssert.AreEqual(new[] { "BBB", "AAA", "CCC" }, top.ConvertAll(e => e.initials));
            Assert.AreEqual(4, lb.TopAllTime(10).Count);
            Assert.AreEqual(4, lb.RankForScore(500, "2027-01-10"));
            Assert.AreEqual(1, lb.RankForScore(901, "2027-01-10"));
        }

        [Test]
        public void Leaderboard_ClearDay_RemovesOnlyThatDay()
        {
            var lb = new Leaderboard(new LeaderboardData());
            lb.Add(E("AAA", 1, "d1"));
            lb.Add(E("BBB", 2, "d2"));
            Assert.AreEqual(1, lb.ClearDay("d1"));
            Assert.AreEqual(1, lb.Count);
            Assert.AreEqual(0, lb.PlaysOnDay("d1"));
        }

        [Test]
        public void Leaderboard_PrunesLowestScores()
        {
            var lb = new Leaderboard(new LeaderboardData(), 10);
            for (int i = 0; i < 25; i++)
            {
                lb.Add(E("AAA", i, "d", i));
            }

            Assert.AreEqual(10, lb.Count);
            Assert.AreEqual(24, lb.TopAllTime(1)[0].score);
            Assert.AreEqual(15, lb.TopAllTime(10)[9].score);
        }

        [Test]
        public void Leaderboard_SurvivesNullsFromAHandEditedFile()
        {
            var data = new LeaderboardData { entries = new List<LeaderboardEntry> { null, E("AAA", 3, "d") } };
            var lb = new Leaderboard(data);
            Assert.AreEqual(1, lb.Count);
        }

        [TestCase("ab", "ABA")]
        [TestCase("x-y-z-w", "XYZ")]
        [TestCase(null, "AAA")]
        [TestCase("9z", "ZAA")]
        public void Initials_Normalize(string raw, string expected)
        {
            Assert.AreEqual(expected, InitialsFilter.Normalize(raw));
        }

        [Test]
        public void Initials_BlockList_AndExtraList()
        {
            Assert.IsFalse(InitialsFilter.IsAllowed("ass"));
            Assert.IsTrue(InitialsFilter.IsAllowed("REX"));
            Assert.IsFalse(InitialsFilter.IsAllowed("REX", new[] { "rex" }));
        }

        [Test]
        public void Initials_StepWrapsAround()
        {
            Assert.AreEqual('Z', InitialsFilter.Step('A', -1));
            Assert.AreEqual('A', InitialsFilter.Step('Z', 1));
            Assert.AreEqual('C', InitialsFilter.Step('A', 28));
        }

        [Test]
        public void BoothLog_RoundTrips_AndSummarizesPerHour()
        {
            var runs = new List<BoothRun>
            {
                new BoothRun { LocalTime = new DateTime(2027, 1, 10, 14, 5, 0), Initials = "AAA", Score = 1000, Tracking = 0.5f, Callouts = 0.75f, Archetype = "SCANNER" },
                new BoothRun { LocalTime = new DateTime(2027, 1, 10, 14, 40, 0), Initials = "BBB", Score = 3000, Tracking = 0.8f, Callouts = 0.9f, Archetype = "HAWK EYE" },
                new BoothRun { LocalTime = new DateTime(2027, 1, 10, 15, 1, 0), Initials = "", Score = 0, Completed = false }
            };
            var lines = new List<string> { BoothLog.Header };
            runs.ForEach(r => lines.Add(BoothLog.ToCsvRow(r)));
            var parsed = BoothLog.Parse(lines);
            Assert.AreEqual(3, parsed.Count);
            Assert.AreEqual("BBB", parsed[1].Initials);
            Assert.AreEqual(0.8f, parsed[1].Tracking, 1e-4f);
            Assert.IsFalse(parsed[2].Completed);

            string summary = BoothLog.Summary(parsed);
            StringAssert.Contains("runs,3", summary);
            StringAssert.Contains("completed,2", summary);
            StringAssert.Contains("average_score,2000", summary);
            StringAssert.Contains("2027-01-10 14:00,2", summary);
            StringAssert.Contains("2027-01-10 15:00,1", summary);
        }

        [Test]
        public void Config_SanitizeRepairsBrokenValues()
        {
            var c = new GameConfig { phases = new PhaseConfig[0], roundSeconds = -5f, lockRadius = 0f };
            c.Sanitize();
            Assert.AreEqual(3, c.phases.Length);
            Assert.AreEqual(15f, c.roundSeconds);
            Assert.That(c.lockRadius, Is.GreaterThanOrEqualTo(c.coreRadius));

            var unordered = GameConfig.CreateDefault();
            unordered.phases = new[] { new PhaseConfig { name = "B", startSeconds = 30f }, new PhaseConfig { name = "A", startSeconds = 5f } };
            unordered.Sanitize();
            Assert.AreEqual("A", unordered.phases[0].name);
            Assert.AreEqual(0f, unordered.phases[0].startSeconds);
        }

        [Test]
        public void Report_FindsBlindSide_OnlyWithEnoughEvidence()
        {
            var s = new RoundStats();
            // Left side: 1 of 5. Other sides: 4 of 4.
            s.ThreatsByDirection[(int)Direction.West] = 5;
            s.HitsByDirection[(int)Direction.West] = 1;
            foreach (var d in new[] { Direction.North, Direction.East, Direction.South })
            {
                s.ThreatsByDirection[(int)d] = 4;
                s.HitsByDirection[(int)d] = 4;
            }

            Assert.AreEqual(Direction.West, AwarenessReport.FindBlindSide(s));

            var thin = new RoundStats();
            thin.ThreatsByDirection[(int)Direction.West] = 1;
            thin.ThreatsByDirection[(int)Direction.East] = 1;
            thin.HitsByDirection[(int)Direction.East] = 1;
            Assert.IsNull(AwarenessReport.FindBlindSide(thin));
        }

        [Test]
        public void Report_DoesNotCallOneExtraMissABlindSide()
        {
            var s = new RoundStats();
            foreach (var d in DirectionUtil.All)
            {
                s.ThreatsByDirection[(int)d] = 8;
                s.HitsByDirection[(int)d] = 7;
            }

            s.HitsByDirection[(int)Direction.South] = 5;
            Assert.IsNull(AwarenessReport.FindBlindSide(s));
            s.HitsByDirection[(int)Direction.South] = 2;
            Assert.AreEqual(Direction.South, AwarenessReport.FindBlindSide(s));
        }

        [Test]
        public void Classify_NamesTheStrongerSkill_UntilBothTargetsAreMet()
        {
            var c = GameConfig.CreateDefault().Sanitize();
            Assert.AreEqual(Archetype.HawkEye, AwarenessReport.Classify(0.8f, 0.85f, 30, c));
            Assert.AreEqual(Archetype.LaserFocus, AwarenessReport.Classify(0.95f, 0.7f, 30, c));
            Assert.AreEqual(Archetype.Scanner, AwarenessReport.Classify(0.5f, 0.75f, 30, c));
            Assert.AreEqual(Archetype.WarmingUp, AwarenessReport.Classify(0.4f, 0.4f, 30, c));
            Assert.AreEqual(Archetype.WarmingUp, AwarenessReport.Classify(0f, 0f, 0, c));
        }
    }
}
