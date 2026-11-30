using System;
using System.Threading.Tasks;

namespace PartyRoyale.Core
{
    public enum EconomyResult
    {
        Ok,
        NotEnoughCoins,
        NotEnoughGems,
        AlreadyClaimed,
        AlreadyOwned,
        NotOwned,
        NotReady,
        LevelTooLow,
        PremiumRequired,
        DailyCapReached,
        UnknownItem,
        InvalidInput,
        /// <summary>Online service could not reach the server (or the server failed).</summary>
        Offline,
        /// <summary>Server refused because of too many requests (rate limit).</summary>
        TooManyRequests,
    }

    public enum PassTierState { Locked, PremiumRequired, Claimable, Claimed }

    public readonly struct EconomyResponse
    {
        public readonly EconomyResult Result;
        public readonly int Coins;
        public readonly int Gems;
        public readonly int Xp;
        public readonly Reward Granted;
        public readonly int LevelBefore;
        public readonly int LevelAfter;

        public bool Ok => Result == EconomyResult.Ok;
        public bool LeveledUp => LevelAfter > LevelBefore;

        public EconomyResponse(EconomyResult result, int coins = 0, int gems = 0, int xp = 0,
            Reward granted = null, int levelBefore = 0, int levelAfter = 0)
        {
            Result = result; Coins = coins; Gems = gems; Xp = xp; Granted = granted;
            LevelBefore = levelBefore; LevelAfter = levelAfter;
        }

        public static EconomyResponse Fail(EconomyResult r) => new EconomyResponse(r);
    }

    /// <summary>What the client reports at match end. The service (later a Cloud Function) computes the reward.</summary>
    public readonly struct MatchResultInput
    {
        /// <summary>1-based placement; the team's place in team modes.</summary>
        public readonly int Placement;
        /// <summary>Rounds the local player won personally.</summary>
        public readonly int RoundWins;
        /// <summary>Bazar items the local player collected.</summary>
        public readonly int ItemsCollected;
        public readonly int RoundsPlayed;

        public MatchResultInput(int placement, int roundWins, int itemsCollected, int roundsPlayed)
        {
            Placement = placement; RoundWins = roundWins; ItemsCollected = itemsCollected; RoundsPlayed = roundsPlayed;
        }
    }

    /// <summary>
    /// The only way the game changes coins, gems, XP and inventory. Reads are synchronous from the
    /// last known state; writes are async so the Firebase implementation (Phase 6) can drop in.
    /// The client never grants itself rewards: it asks the service.
    /// </summary>
    public interface IEconomyService
    {
        event Action Changed;

        int Coins { get; }
        int Gems { get; }
        int Xp { get; }
        int Level { get; }
        int XpIntoLevel { get; }
        string EquippedSkin { get; }
        string EquippedTrail { get; }
        bool HasPremiumPass { get; }
        bool Owns(CosmeticKind kind, string id);

        /// <summary>Index 0..6 of the next daily reward in the cycle.</summary>
        int DailyIndex { get; }
        bool CanClaimDaily { get; }
        Task<EconomyResponse> ClaimDaily();

        /// <summary>Lifetime stats; not affected by the daily quest reset.</summary>
        int LifetimeMatchesPlayed { get; }
        int LifetimeRoundsWon { get; }
        int LifetimeItemsCollected { get; }

        /// <summary>Today's progress toward a quest (quests reset daily).</summary>
        int QuestProgress(string questId);
        bool IsQuestClaimed(string questId);
        bool CanClaimQuest(string questId);
        Task<EconomyResponse> ClaimQuest(string questId);

        int AdsRemainingToday { get; }
        Task<EconomyResponse> GrantAdReward();

        Task<EconomyResponse> Buy(CosmeticKind kind, string id);
        Task<EconomyResponse> Equip(CosmeticKind kind, string id);

        PassTierState GetPassTierState(int tier, PassTrack track);
        Task<EconomyResponse> ClaimPassTier(int tier, PassTrack track);
        Task<EconomyResponse> UnlockPremiumPass();

        Task<EconomyResponse> SubmitMatchResult(MatchResultInput input);

        /// <summary>Coins from the last match, and whether the rewarded-ad bonus (same amount again) is still available.</summary>
        int LastMatchCoins { get; }
        bool CanDoubleMatchReward { get; }
        /// <summary>Call after the player watched a rewarded ad. Uses one of the daily ad slots.</summary>
        Task<EconomyResponse> DoubleMatchReward();

        /// <summary>Free spin after a rewarded ad: weighted prize from the spin table. Uses one daily ad slot.</summary>
        Task<EconomyResponse> Spin();

        bool OwnsBundle(string bundleId);
        bool BundleAvailable(string bundleId);
        Task<EconomyResponse> BuyBundle(string bundleId);

        /// <summary>Hands a Google Play purchase to the server for verification; the server grants gems or the pass.</summary>
        Task<EconomyResponse> VerifyPurchase(string productId, string purchaseToken);

        Task ResetProgress();
    }
}
