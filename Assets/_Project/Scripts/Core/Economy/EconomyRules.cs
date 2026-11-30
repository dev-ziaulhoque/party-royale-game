using System;

namespace PartyRoyale.Core
{
    public readonly struct MatchReward
    {
        public readonly int Coins;
        public readonly int Xp;
        public readonly int Gems;

        public MatchReward(int coins, int xp, int gems) { Coins = coins; Xp = xp; Gems = gems; }
    }

    /// <summary>Pure formulas from the prototype (finishMatch, lvl). Shared by the local service and, later, Cloud Functions tests.</summary>
    public static class EconomyRules
    {
        /// <summary>Level = floor(xp / xpPerLevel) + 1.</summary>
        public static int LevelFor(int xp, int xpPerLevel) => Math.Max(0, xp) / xpPerLevel + 1;

        public static int XpIntoLevel(int xp, int xpPerLevel) => Math.Max(0, xp) % xpPerLevel;

        /// <summary>
        /// coins = placementCoins[min(last, placement-1)] + roundWins * roundWinCoins;
        /// xp = max(xpMinimum, xpForFirst - (placement-1) * xpLostPerPlace); gems only for 1st place.
        /// Placement is the team's place in team modes.
        /// </summary>
        public static MatchReward ForMatch(EconomyConfig c, int placement, int roundWins)
        {
            if (placement < 1) throw new ArgumentOutOfRangeException(nameof(placement));
            int idx = Math.Min(c.matchPlacementCoins.Length - 1, placement - 1);
            int coins = c.matchPlacementCoins[idx] + Math.Max(0, roundWins) * c.roundWinCoins;
            int xp = Math.Max(c.xpMinimum, c.xpForFirstPlace - (placement - 1) * c.xpLostPerPlace);
            int gems = placement == 1 ? c.gemsForMatchWin : 0;
            return new MatchReward(coins, xp, gems);
        }

        public static string PassKey(int tier, PassTrack track) => (track == PassTrack.Free ? "f" : "p") + tier;
    }
}
