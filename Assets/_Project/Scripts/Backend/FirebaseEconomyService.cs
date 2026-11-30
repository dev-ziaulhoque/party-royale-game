using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using Firebase.Firestore;
using Firebase.Functions;
using Google.MiniJSON;
using PartyRoyale.Core;
using UnityEngine;

namespace PartyRoyale.Backend
{
    /// <summary>
    /// Online economy: every change is a Cloud Function call (the server owns coins, gems, XP, inventory).
    /// The server returns the whole profile, which is mirrored into an in-memory LocalEconomyService so all
    /// reads (level, quest progress, pass states, daily availability) use exactly the same rules as offline.
    /// The mirror uses Bangladesh time, the server's day boundary.
    /// </summary>
    public sealed class FirebaseEconomyService : IEconomyService, IFriendsService
    {
        readonly LocalEconomyService mirror;
        readonly FirebaseFunctions functions;
        readonly FirebaseFirestore db;
        readonly string uid;
        readonly List<FriendEntry> friends = new List<FriendEntry>();
        ListenerRegistration friendsListener;

        public event Action Changed;
        public event Action FriendsChanged;

        FirebaseEconomyService(EconomyConfig config, string region, string userId)
        {
            mirror = new LocalEconomyService(config, new InMemorySaveStore(), new DhakaClock());
            mirror.Changed += () => Changed?.Invoke();
            functions = FirebaseFunctions.GetInstance(region);
            db = FirebaseFirestore.DefaultInstance;
            uid = userId;
        }

        /// <summary>Creates the service and loads (or creates) the player's profile on the server.</summary>
        public static async Task<FirebaseEconomyService> CreateAsync(EconomyConfig config, string region, string userId)
        {
            var s = new FirebaseEconomyService(config, region, userId);
            var r = await s.Call("bootstrapProfile", null);
            if (!r.ok) return null;
            s.ListenFriends();
            return s;
        }

        public void Dispose() => friendsListener?.Stop();

        /// <summary>Re-raises Changed so screens refresh after the app swaps to this service.</summary>
        public void NotifyChanged() => Changed?.Invoke();

        // ---------- reads (mirror) ----------
        public int Coins => mirror.Coins;
        public int Gems => mirror.Gems;
        public int Xp => mirror.Xp;
        public int Level => mirror.Level;
        public int XpIntoLevel => mirror.XpIntoLevel;
        public string EquippedSkin => mirror.EquippedSkin;
        public string EquippedTrail => mirror.EquippedTrail;
        public bool HasPremiumPass => mirror.HasPremiumPass;
        public bool Owns(CosmeticKind kind, string id) => mirror.Owns(kind, id);
        public int DailyIndex => mirror.DailyIndex;
        public bool CanClaimDaily => mirror.CanClaimDaily;
        public int LifetimeMatchesPlayed => mirror.LifetimeMatchesPlayed;
        public int LifetimeRoundsWon => mirror.LifetimeRoundsWon;
        public int LifetimeItemsCollected => mirror.LifetimeItemsCollected;
        public int QuestProgress(string questId) => mirror.QuestProgress(questId);
        public bool IsQuestClaimed(string questId) => mirror.IsQuestClaimed(questId);
        public bool CanClaimQuest(string questId) => mirror.CanClaimQuest(questId);
        public int AdsRemainingToday => mirror.AdsRemainingToday;
        public int LastMatchCoins => mirror.LastMatchCoins;
        public bool CanDoubleMatchReward => mirror.CanDoubleMatchReward;
        public bool OwnsBundle(string bundleId) => mirror.OwnsBundle(bundleId);
        public bool BundleAvailable(string bundleId) => mirror.BundleAvailable(bundleId);
        public PassTierState GetPassTierState(int tier, PassTrack track) => mirror.GetPassTierState(tier, track);
        public string MyFriendCode => mirror.MyFriendCode;
        public IReadOnlyList<FriendEntry> Friends => friends;

        // ---------- writes (Cloud Functions) ----------
        public Task<EconomyResponse> ClaimDaily() => Change("claimDaily", null);
        public Task<EconomyResponse> ClaimQuest(string questId) => Change("claimQuest", new Dictionary<string, object> { { "questId", questId } });
        public Task<EconomyResponse> GrantAdReward() => Change("grantAdReward", null);
        public Task<EconomyResponse> Buy(CosmeticKind kind, string id) => Change("buyItem", Item(kind, id));
        public Task<EconomyResponse> Equip(CosmeticKind kind, string id) => Change("equipItem", Item(kind, id));
        public Task<EconomyResponse> DoubleMatchReward() => Change("doubleMatchReward", null);
        public Task<EconomyResponse> Spin() => Change("spin", null);
        public Task<EconomyResponse> BuyBundle(string bundleId) => Change("buyBundle", new Dictionary<string, object> { { "id", bundleId } });
        public Task<EconomyResponse> VerifyPurchase(string productId, string purchaseToken) =>
            Change("verifyPurchase", new Dictionary<string, object> { { "productId", productId }, { "purchaseToken", purchaseToken } });

        public Task<EconomyResponse> UnlockPremiumPass() => Change("unlockPremiumPass", null);

        public Task<EconomyResponse> ClaimPassTier(int tier, PassTrack track) =>
            Change("claimPassTier", new Dictionary<string, object> { { "tier", tier }, { "premium", track == PassTrack.Premium } });

        public Task<EconomyResponse> SubmitMatchResult(MatchResultInput i) =>
            Change("submitMatchResult", new Dictionary<string, object>
            {
                { "placement", i.Placement }, { "roundWins", i.RoundWins },
                { "itemsCollected", i.ItemsCollected }, { "roundsPlayed", i.RoundsPlayed },
            });

        /// <summary>Online progress lives on the server; "reset" only clears local settings-independent caches.</summary>
        public Task ResetProgress() => Task.CompletedTask;

        public async Task<FriendAddResult> AddFriendAsync(string input)
        {
            string code = FriendCode.Normalize(input);
            if (!FriendCode.IsValid(code)) return FriendAddResult.InvalidCode;
            if (code == MyFriendCode) return FriendAddResult.IsYou;
            try
            {
                await functions.GetHttpsCallable("createFriend", new HttpsCallableOptions()).CallAsync(new Dictionary<string, object> { { "code", code } });
                return FriendAddResult.Added;
            }
            catch (FunctionsException e)
            {
                switch (e.ErrorCode)
                {
                    case FunctionsErrorCode.NotFound: return FriendAddResult.NotFound;
                    case FunctionsErrorCode.AlreadyExists: return FriendAddResult.AlreadyAdded;
                    case FunctionsErrorCode.InvalidArgument: return e.Message.Contains("own") ? FriendAddResult.IsYou : FriendAddResult.InvalidCode;
                    default: return FriendAddResult.Offline;
                }
            }
            catch (Exception) { return FriendAddResult.Offline; }
        }

        // ---------- internals ----------
        static Dictionary<string, object> Item(CosmeticKind kind, string id) =>
            new Dictionary<string, object> { { "kind", kind == CosmeticKind.Skin ? "skin" : "trail" }, { "id", id } };

        async Task<EconomyResponse> Change(string fn, object data)
        {
            int coins = mirror.Coins, gems = mirror.Gems, xp = mirror.Xp, level = mirror.Level;
            var r = await Call(fn, data);
            if (!r.ok) return EconomyResponse.Fail(r.error);
            Reward granted = null;
            if (r.result is IDictionary res && res.Contains("reward") && res["reward"] is IDictionary rw)
                granted = new Reward { kind = (RewardKind)Convert.ToInt32(rw["kind"]), amount = Convert.ToInt32(rw["amount"]), itemId = rw["itemId"] as string };
            return new EconomyResponse(EconomyResult.Ok, mirror.Coins - coins, mirror.Gems - gems, mirror.Xp - xp, granted, level, mirror.Level);
        }

        async Task<(bool ok, EconomyResult error, object result)> Call(string fn, object data)
        {
            try
            {
                var call = functions.GetHttpsCallable(fn, new HttpsCallableOptions());
                var res = data == null ? await call.CallAsync() : await call.CallAsync(data);
                if (res.Data is IDictionary d)
                {
                    if (d.Contains("profile")) ApplyProfile(d["profile"]);
                    return (true, EconomyResult.Ok, d.Contains("result") ? d["result"] : null);
                }
                return (true, EconomyResult.Ok, null);
            }
            catch (FunctionsException e)
            {
                Debug.LogWarning($"[PartyRoyale] {fn} failed: {e.ErrorCode} {e.Message}");
                return (false, Map(e), null);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[PartyRoyale] {fn} failed: {e.Message}");
                return (false, EconomyResult.Offline, null);
            }
        }

        void ApplyProfile(object profile)
        {
            var p = JsonUtility.FromJson<PlayerProfile>(Json.Serialize(profile));
            mirror.ReplaceProfile(p);
        }

        /// <summary>Maps server errors (messages in backend/functions/src/economy.ts) to client results.</summary>
        static EconomyResult Map(FunctionsException e)
        {
            string m = e.Message ?? "";
            switch (e.ErrorCode)
            {
                case FunctionsErrorCode.ResourceExhausted: return m.Contains("ad") ? EconomyResult.DailyCapReached : EconomyResult.TooManyRequests;
                case FunctionsErrorCode.NotFound: return EconomyResult.UnknownItem;
                case FunctionsErrorCode.InvalidArgument: return EconomyResult.InvalidInput;
                case FunctionsErrorCode.PermissionDenied: return EconomyResult.PremiumRequired;
                case FunctionsErrorCode.AlreadyExists: return EconomyResult.AlreadyOwned;
                case FunctionsErrorCode.FailedPrecondition:
                    if (m.Contains("coins")) return EconomyResult.NotEnoughCoins;
                    if (m.Contains("gems")) return EconomyResult.NotEnoughGems;
                    if (m.Contains("Level")) return EconomyResult.LevelTooLow;
                    if (m.Contains("Not owned")) return EconomyResult.NotOwned;
                    if (m.Contains("not done")) return EconomyResult.NotReady;
                    return EconomyResult.AlreadyClaimed;
                default: return EconomyResult.Offline;
            }
        }

        void ListenFriends()
        {
            friendsListener = db.Collection("users").Document(uid).Collection("friends").Listen(snap =>
            {
                friends.Clear();
                foreach (var doc in snap.Documents)
                {
                    doc.TryGetValue("name", out string name, ServerTimestampBehavior.None);
                    doc.TryGetValue("friendCode", out string code, ServerTimestampBehavior.None);
                    friends.Add(new FriendEntry { Code = code, Name = string.IsNullOrEmpty(name) ? "Player" : name, Pending = false });
                }
                FriendsChanged?.Invoke();
            });
        }
    }
}
