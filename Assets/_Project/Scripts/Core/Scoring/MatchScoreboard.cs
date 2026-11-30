using System;
using System.Collections.Generic;

namespace PartyRoyale.Core
{
    public readonly struct TeamStanding
    {
        public readonly int Team;
        public readonly int Points;
        /// <summary>Best (lowest) last-round rank among members; tie-breaker.</summary>
        public readonly int BestLastRank;
        public readonly int[] Members;

        public TeamStanding(int team, int points, int bestLastRank, int[] members)
        {
            Team = team; Points = points; BestLastRank = bestLastRank; Members = members;
        }
    }

    /// <summary>
    /// Accumulates round points and ranks players/teams. Port of prototype endRound/finishMatch:
    /// - each round adds rankPoints[rank] to the player at that rank and records lastRank (1-based);
    /// - individual order: points desc, then last-round rank asc, then player index;
    /// - teams (team = index / teamSize): summed points desc, then best member last-round rank asc, then team index.
    /// </summary>
    public sealed class MatchScoreboard
    {
        readonly int[] rankPoints;
        readonly int[] points;
        readonly int[] lastRank;

        public int PlayerCount { get; }
        public int TeamSize { get; }
        public int TeamCount => PlayerCount / TeamSize;
        public bool IsTeamMode => TeamSize > 1;
        public int RoundsPlayed { get; private set; }

        public MatchScoreboard(ScoringConfig config, int playerCount, int teamSize)
            : this(config.rankPoints, playerCount, teamSize) { }

        public MatchScoreboard(IReadOnlyList<int> rankPoints, int playerCount, int teamSize)
        {
            if (playerCount < 1) throw new ArgumentOutOfRangeException(nameof(playerCount));
            if (teamSize < 1 || playerCount % teamSize != 0)
                throw new ArgumentException($"teamSize {teamSize} must divide playerCount {playerCount}");
            if (rankPoints == null || rankPoints.Count < playerCount)
                throw new ArgumentException("rankPoints must have an entry for every rank");

            PlayerCount = playerCount;
            TeamSize = teamSize;
            this.rankPoints = new int[playerCount];
            for (int i = 0; i < playerCount; i++) this.rankPoints[i] = rankPoints[i];
            points = new int[playerCount];
            lastRank = new int[playerCount];
            for (int i = 0; i < playerCount; i++) lastRank[i] = playerCount;
        }

        public int PointsOf(int player) => points[player];
        public int LastRankOf(int player) => lastRank[player];
        public int TeamOf(int player) => player / TeamSize;
        public int PointsForRank(int rankIndex) => rankPoints[rankIndex];

        /// <summary>Adds one round. <paramref name="standings"/> lists player indices best to worst.</summary>
        public void AddRound(IReadOnlyList<int> standings)
        {
            ValidateStandings(standings);
            for (int r = 0; r < standings.Count; r++)
            {
                int p = standings[r];
                points[p] += rankPoints[r];
                lastRank[p] = r + 1;
            }
            RoundsPlayed++;
        }

        /// <summary>Player indices best to worst.</summary>
        public int[] IndividualRanking()
        {
            var order = new int[PlayerCount];
            for (int i = 0; i < PlayerCount; i++) order[i] = i;
            StableSort(order, CompareIndividuals);
            return order;
        }

        public TeamStanding[] TeamRanking()
        {
            var teams = new TeamStanding[TeamCount];
            for (int t = 0; t < TeamCount; t++)
            {
                var members = new int[TeamSize];
                int sum = 0, best = int.MaxValue;
                for (int m = 0; m < TeamSize; m++)
                {
                    int p = t * TeamSize + m;
                    members[m] = p;
                    sum += points[p];
                    best = Math.Min(best, lastRank[p]);
                }
                teams[t] = new TeamStanding(t, sum, best, members);
            }
            StableSort(teams, (a, b) => a.Points != b.Points ? b.Points.CompareTo(a.Points) : a.BestLastRank.CompareTo(b.BestLastRank));
            return teams;
        }

        /// <summary>1-based final placement of a player: their team's place in team modes, otherwise their own.</summary>
        public int PlacementOf(int player)
        {
            if (IsTeamMode)
            {
                var teams = TeamRanking();
                int team = TeamOf(player);
                for (int i = 0; i < teams.Length; i++)
                    if (teams[i].Team == team) return i + 1;
            }
            return Array.IndexOf(IndividualRanking(), player) + 1;
        }

        int CompareIndividuals(int a, int b)
        {
            if (points[a] != points[b]) return points[b].CompareTo(points[a]);
            return lastRank[a].CompareTo(lastRank[b]);
        }

        void ValidateStandings(IReadOnlyList<int> standings)
        {
            if (standings == null || standings.Count != PlayerCount)
                throw new ArgumentException($"standings must list all {PlayerCount} players");
            var seen = new bool[PlayerCount];
            foreach (int p in standings)
            {
                if (p < 0 || p >= PlayerCount || seen[p])
                    throw new ArgumentException("standings must be a permutation of player indices");
                seen[p] = true;
            }
        }

        /// <summary>Insertion sort: stable, so equal items keep index order like the prototype's Array.sort.</summary>
        static void StableSort<T>(T[] items, Comparison<T> compare)
        {
            for (int i = 1; i < items.Length; i++)
            {
                T x = items[i];
                int j = i - 1;
                while (j >= 0 && compare(items[j], x) > 0)
                {
                    items[j + 1] = items[j];
                    j--;
                }
                items[j + 1] = x;
            }
        }
    }
}
