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

        /// <summary>Weighted pick from the spin table; <paramref name="roll"/> is uniform in [0,1).</summary>
        public static SpinPrize PickSpinPrize(EconomyConfig c, double roll)
        {
            int total = 0;
            foreach (var p in c.spinTable) total += Math.Max(0, p.weight);
            double target = Math.Min(Math.Max(roll, 0.0), 0.999999) * total;
            double acc = 0;
            foreach (var p in c.spinTable)
            {
                acc += Math.Max(0, p.weight);
                if (target < acc) return p;
            }
            return c.spinTable[c.spinTable.Length - 1];
        }

        public static string PassKey(int tier, PassTrack track) => (track == PassTrack.Free ? "f" : "p") + tier;
    }
}

namespace PartyRoyale.Core
{
    /// <summary>
    /// Interstitial rules (Build Guide section 10): one every N finished matches, none during the first
    /// grace days, and only between matches (never mid-round; callers show it on Results/Home).
    /// </summary>
    public static class InterstitialPolicy
    {
        public static bool ShouldShow(int matchesPlayed, int daysSinceFirstPlay, int shownAtMatch, EconomyConfig c) =>
            matchesPlayed > 0 &&
            daysSinceFirstPlay >= c.interstitialGraceDays &&
            matchesPlayed - shownAtMatch >= c.interstitialEveryMatches;
    }
}
