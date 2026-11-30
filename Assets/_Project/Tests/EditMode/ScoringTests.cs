using System;
using NUnit.Framework;
using PartyRoyale.Core;
using UnityEngine;

namespace PartyRoyale.Tests
{
    public class ScoringTests
    {
        static readonly int[] Identity = { 0, 1, 2, 3, 4, 5, 6, 7 };
        ScoringConfig config;

        [SetUp] public void SetUp() => config = ScriptableObject.CreateInstance<ScoringConfig>();
        [TearDown] public void TearDown() => UnityEngine.Object.DestroyImmediate(config);

        [Test]
        public void RankPoints_MatchPrototype()
        {
            CollectionAssert.AreEqual(new[] { 10, 8, 6, 5, 4, 3, 2, 1 }, config.rankPoints);
        }

        [Test]
        public void AddRound_AwardsPointsByRank_AndRecordsLastRank()
        {
            var sb = new MatchScoreboard(config, 8, 1);
            sb.AddRound(new[] { 3, 0, 1, 2, 4, 5, 6, 7 });
            Assert.AreEqual(10, sb.PointsOf(3));
            Assert.AreEqual(8, sb.PointsOf(0));
            Assert.AreEqual(1, sb.PointsOf(7));
            Assert.AreEqual(1, sb.LastRankOf(3));
            Assert.AreEqual(2, sb.LastRankOf(0));
            Assert.AreEqual(1, sb.RoundsPlayed);
        }

        [Test]
        public void Points_AccumulateOverThreeRounds()
        {
            var sb = new MatchScoreboard(config, 8, 1);
            sb.AddRound(Identity);                          // p0 10
            sb.AddRound(new[] { 1, 0, 2, 3, 4, 5, 6, 7 });  // p0 8
            sb.AddRound(new[] { 2, 3, 0, 1, 4, 5, 6, 7 });  // p0 6
            Assert.AreEqual(24, sb.PointsOf(0));
            Assert.AreEqual(3, sb.RoundsPlayed);
        }

        [Test]
        public void IndividualRanking_TieBrokenByLastRoundRank()
        {
            var sb = new MatchScoreboard(config, 8, 1);
            // Round 1: p0 1st (10), p1 2nd (8). Round 2: p1 1st (10), p0 2nd (8). Both 18; p1 better last round.
            sb.AddRound(Identity);
            sb.AddRound(new[] { 1, 0, 2, 3, 4, 5, 6, 7 });
            var order = sb.IndividualRanking();
            Assert.AreEqual(1, order[0]);
            Assert.AreEqual(0, order[1]);
            Assert.AreEqual(2, sb.PlacementOf(0));
        }

        [Test]
        public void IndividualRanking_BeforeAnyRound_IsIndexOrder()
        {
            var sb = new MatchScoreboard(config, 8, 1);
            CollectionAssert.AreEqual(Identity, sb.IndividualRanking());
        }

        [Test]
        public void Duo_TeamsAreConsecutivePairs_AndSumPoints()
        {
            var sb = new MatchScoreboard(config, 8, 2);
            Assert.AreEqual(4, sb.TeamCount);
            Assert.AreEqual(0, sb.TeamOf(1));
            Assert.AreEqual(1, sb.TeamOf(2));
            sb.AddRound(new[] { 6, 7, 0, 1, 2, 3, 4, 5 }); // team3: 10+8, team0: 6+5
            var teams = sb.TeamRanking();
            Assert.AreEqual(3, teams[0].Team);
            Assert.AreEqual(18, teams[0].Points);
            Assert.AreEqual(0, teams[1].Team);
            Assert.AreEqual(11, teams[1].Points);
            Assert.AreEqual(2, sb.PlacementOf(0));
            Assert.AreEqual(2, sb.PlacementOf(1));
        }

        [Test]
        public void Squad_TieBrokenByBestMemberLastRank()
        {
            var sb = new MatchScoreboard(config, 8, 4);
            // Team0 = p0..3, team1 = p4..7. Ranks: p4 1st(10), p0 2nd(8), p1 3rd(6), p2 4th(5), p5..p7 5-7th(4,3,2), p3 8th(1)
            // Team0 = 8+6+5+1 = 20, team1 = 10+4+3+2 = 19 -> team0 wins on points.
            sb.AddRound(new[] { 4, 0, 1, 2, 5, 6, 7, 3 });
            Assert.AreEqual(0, sb.TeamRanking()[0].Team);
            // Second round mirrored so totals tie at 39; best last-round rank decides.
            sb.AddRound(new[] { 0, 4, 5, 6, 1, 2, 3, 7 }); // team0: 10+4+3+2=19 → 39, team1: 8+6+5+1=20 → 39
            var teams = sb.TeamRanking();
            Assert.AreEqual(teams[0].Points, teams[1].Points);
            Assert.AreEqual(0, teams[0].Team, "p0 was 1st in the last round");
            Assert.AreEqual(1, teams[0].BestLastRank);
        }

        [Test]
        public void AddRound_RejectsInvalidStandings()
        {
            var sb = new MatchScoreboard(config, 8, 1);
            Assert.Throws<ArgumentException>(() => sb.AddRound(new[] { 0, 1, 2 }));
            Assert.Throws<ArgumentException>(() => sb.AddRound(new[] { 0, 0, 1, 2, 3, 4, 5, 6 }));
            Assert.Throws<ArgumentException>(() => sb.AddRound(new[] { 0, 1, 2, 3, 4, 5, 6, 8 }));
        }

        [Test]
        public void TeamSize_MustDividePlayerCount()
        {
            Assert.Throws<ArgumentException>(() => new MatchScoreboard(config, 8, 3));
        }
    }
}
