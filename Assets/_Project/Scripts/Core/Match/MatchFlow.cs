using System;
using System.Collections.Generic;

namespace PartyRoyale.Core
{
    public enum MatchState { Lobby, Intro, Playing, RoundEnd, Final }

    /// <summary>
    /// Match state machine: Lobby → Intro → Playing → RoundEnd → (Intro … | Final).
    /// Owns the scoreboard and per-player round wins. Timing (3-2-1, round clocks) is done by the views.
    /// </summary>
    public sealed class MatchFlow
    {
        readonly int[] roundWins;

        public MatchSettings Settings { get; }
        public MatchScoreboard Scoreboard { get; private set; }
        public MatchState State { get; private set; } = MatchState.Lobby;
        public int RoundIndex { get; private set; }
        public int RoundCount => Settings.Rounds.Count;
        public MiniGameId CurrentGame => Settings.Rounds[RoundIndex];
        public bool IsLastRound => RoundIndex >= RoundCount - 1;
        /// <summary>Standings of the round that just ended (best to worst), or null.</summary>
        public IReadOnlyList<int> LastRoundStandings { get; private set; }

        public event Action<MatchState> StateChanged;

        readonly IReadOnlyList<int> rankPoints;

        public MatchFlow(MatchSettings settings, ScoringConfig scoring, int playerCount)
            : this(settings, scoring.rankPoints, playerCount) { }

        public MatchFlow(MatchSettings settings, IReadOnlyList<int> rankPoints, int playerCount)
        {
            Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            this.rankPoints = rankPoints;
            roundWins = new int[playerCount];
            Scoreboard = new MatchScoreboard(rankPoints, playerCount, settings.TeamSize);
        }

        public int RoundWinsOf(int player) => roundWins[player];

        public void Start()
        {
            Require(MatchState.Lobby);
            RoundIndex = 0;
            Set(MatchState.Intro);
        }

        public void BeginPlaying()
        {
            Require(MatchState.Intro);
            Set(MatchState.Playing);
        }

        public void EndRound(IReadOnlyList<int> standings)
        {
            Require(MatchState.Playing);
            Scoreboard.AddRound(standings);
            roundWins[standings[0]]++;
            LastRoundStandings = standings;
            Set(MatchState.RoundEnd);
        }

        /// <summary>From RoundEnd go to the next round's Intro, or to Final after the last round.</summary>
        public void Advance()
        {
            Require(MatchState.RoundEnd);
            if (IsLastRound)
            {
                Set(MatchState.Final);
                return;
            }
            RoundIndex++;
            Set(MatchState.Intro);
        }

        /// <summary>Restarts the current round (host left, seat takeover) without touching scores.</summary>
        public void RestartRound()
        {
            if (State != MatchState.Intro && State != MatchState.Playing)
                throw new InvalidOperationException($"Cannot restart a round from {State}");
            Set(MatchState.Intro);
        }

        /// <summary>Back to Lobby with a fresh scoreboard ("Play again").</summary>
        public void Reset()
        {
            Scoreboard = new MatchScoreboard(rankPoints, roundWins.Length, Settings.TeamSize);
            Array.Clear(roundWins, 0, roundWins.Length);
            RoundIndex = 0;
            LastRoundStandings = null;
            Set(MatchState.Lobby);
        }

        void Require(MatchState expected)
        {
            if (State != expected)
                throw new InvalidOperationException($"Match is in {State}, expected {expected}");
        }

        void Set(MatchState s)
        {
            State = s;
            StateChanged?.Invoke(s);
        }
    }
}
