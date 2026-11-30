using System;
using System.Collections.Generic;

namespace PartyRoyale.Core
{
    public enum GameMode { Solo, Duo, Squad, Custom }

    public enum MiniGameId { Arena, Race, Bazar }

    /// <summary>
    /// Mode, team size and round list for one match (prototype R object).
    /// Solo = teams of 1, Duo = 2, Squad = 4. Custom starts at teams of 2 and can be 1, 2 or 4;
    /// its round list is any non-empty subset of the mini-games, always in canonical order.
    /// </summary>
    public sealed class MatchSettings
    {
        public static readonly MiniGameId[] AllMiniGames = { MiniGameId.Arena, MiniGameId.Race, MiniGameId.Bazar };
        public static readonly int[] AllowedCustomTeamSizes = { 1, 2, 4 };

        readonly List<MiniGameId> rounds = new List<MiniGameId>(AllMiniGames);

        public GameMode Mode { get; }
        public int TeamSize { get; private set; }
        public IReadOnlyList<MiniGameId> Rounds => rounds;
        public bool IsTeamMode => TeamSize > 1;

        /// <summary>Human slots in the room screen (prototype R.slots).</summary>
        public int RoomSlots => Mode == GameMode.Solo ? 1 : Mode == GameMode.Duo ? 2 : 4;

        MatchSettings(GameMode mode, int teamSize)
        {
            Mode = mode;
            TeamSize = teamSize;
        }

        public static MatchSettings ForMode(GameMode mode)
        {
            switch (mode)
            {
                case GameMode.Solo: return new MatchSettings(mode, 1);
                case GameMode.Duo: return new MatchSettings(mode, 2);
                case GameMode.Squad: return new MatchSettings(mode, 4);
                case GameMode.Custom: return new MatchSettings(mode, 2);
                default: throw new ArgumentOutOfRangeException(nameof(mode));
            }
        }

        public void SetTeamSize(int size)
        {
            RequireCustom();
            if (Array.IndexOf(AllowedCustomTeamSizes, size) < 0)
                throw new ArgumentOutOfRangeException(nameof(size), "Custom team size must be 1, 2 or 4");
            TeamSize = size;
        }

        public bool IncludesRound(MiniGameId game) => rounds.Contains(game);

        /// <summary>Adds or removes a mini-game. The last remaining round cannot be removed. Returns true if changed.</summary>
        public bool ToggleRound(MiniGameId game)
        {
            RequireCustom();
            if (rounds.Contains(game))
            {
                if (rounds.Count <= 1) return false;
                rounds.Remove(game);
                return true;
            }
            // Insert keeping canonical order (Arena, Race, Bazar).
            int at = 0;
            while (at < rounds.Count && (int)rounds[at] < (int)game) at++;
            rounds.Insert(at, game);
            return true;
        }

        void RequireCustom()
        {
            if (Mode != GameMode.Custom)
                throw new InvalidOperationException("Only custom rooms can change teams or rounds");
        }
    }
}
