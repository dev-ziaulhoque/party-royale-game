using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace PartyRoyale.Core
{
    /// <summary>
    /// Offline stand-in for the server economy (replaced by FirebaseEconomyService in Phase 6).
    /// Rules are the prototype's, plus: daily reward once per local calendar day, rewarded ads capped per day.
    /// Every successful change is saved immediately. Settings live in the same save file.
    /// </summary>
    public sealed class LocalEconomyService : IEconomyService, ISettingsService, IFriendsService
    {
        readonly EconomyConfig config;
        readonly ISaveStore store;
        readonly IClock clock;
        SaveData data;

        public event Action Changed;
        public event Action SettingsChanged;
        public event Action FriendsChanged;

        public LocalEconomyService(EconomyConfig config, ISaveStore store, IClock clock)
        {
            this.config = config ? config : throw new ArgumentNullException(nameof(config));
            this.store = store ?? throw new ArgumentNullException(nameof(store));
            this.clock = clock ?? throw new ArgumentNullException(nameof(clock));
            data = Load();
            if (needsSave) { needsSave = false; Persist(); }
        }

        /// <summary>Set when loading had to create data that must be kept (e.g. a new friend code).</summary>
        bool needsSave;

        // ---------- friends (offline: your code + codes you added, pending until online) ----------
        public string MyFriendCode => P.friendCode;

        public IReadOnlyList<FriendEntry> Friends
        {
            get
            {
                var list = new List<FriendEntry>(P.friendCodes.Count);
                foreach (var code in P.friendCodes) list.Add(new FriendEntry { Code = code, Name = "P-" + code, Pending = true });
                return list;
            }
        }

        public Task<FriendAddResult> AddFriendAsync(string input) => Task.FromResult(AddFriend(input));

        public FriendAddResult AddFriend(string input)
        {
            string code = FriendCode.Normalize(input);
            if (!FriendCode.IsValid(code)) return FriendAddResult.InvalidCode;
            if (code == P.friendCode) return FriendAddResult.IsYou;
            if (P.friendCodes.Contains(code)) return FriendAddResult.AlreadyAdded;
            P.friendCodes.Insert(0, code);
            Persist();
            FriendsChanged?.Invoke();
            return FriendAddResult.Added;
        }

        /// <summary>Replaces the whole profile (used by the online service to mirror the server's copy).</summary>
        public void ReplaceProfile(PlayerProfile profile)
        {
            data.profile = profile ?? NewProfile();
            Repair(data);
            Persist();
            Changed?.Invoke();
        }

        public PlayerProfile ProfileSnapshot => P;

        PlayerProfile P => data.profile;
        string Today => clock.Now.ToString("yyyy-MM-dd");

        /// <summary>Settings share the save file; call <see cref="SaveSettings"/> after editing.</summary>
        public GameSettingsData Settings => data.settings;

        public void SaveSettings()
        {
            if (data.settings.frameRate != 30 && data.settings.frameRate != 60) data.settings.frameRate = 60;
            data.settings.sensitivity = Mathf.Clamp(data.settings.sensitivity, GameSettingsData.MinSensitivity, GameSettingsData.MaxSensitivity);
            Persist();
            SettingsChanged?.Invoke();
        }

        /// <summary>Whole days left until the season ends (0 when over). Shown on the Home banner.</summary>
        public int SeasonDaysLeft => SeasonClock.DaysLeft(clock.Now, config.seasonEndDate);

        // ---------- reads ----------
        public int Coins => P.coins;
        public int Gems => P.gems;
        public int Xp => P.xp;
        public int Level => EconomyRules.LevelFor(P.xp, config.xpPerLevel);
        public int XpIntoLevel => EconomyRules.XpIntoLevel(P.xp, config.xpPerLevel);
        public string EquippedSkin => P.skin;
        public string EquippedTrail => P.trail;
        public bool HasPremiumPass => P.premiumPass;

        public bool Owns(CosmeticKind kind, string id) => Owned(kind).Contains(id);

        public int DailyIndex => P.dailyCount % config.dailyRewards.Length;
        public bool CanClaimDaily => P.lastDailyDate != Today;

        public int LifetimeMatchesPlayed => P.matchesPlayed;
        public int LifetimeRoundsWon => P.roundsWon;
        public int LifetimeItemsCollected => P.itemsCollected;

        /// <summary>True when the stored quest day is not today, i.e. today's quests start from zero.</summary>
        bool QuestsStale => config.questsResetDaily && P.questDate != Today;

        public int QuestProgress(string questId)
        {
            var q = config.FindQuest(questId);
            if (q == null || QuestsStale) return 0;
            switch (q.type)
            {
                case QuestType.PlayMatches: return P.questMatches;
                case QuestType.WinRounds: return P.questRoundsWon;
                case QuestType.CollectItems: return P.questItems;
                default: return 0;
            }
        }

        public bool IsQuestClaimed(string questId) => !QuestsStale && P.claimedQuests.Contains(questId);

        public bool CanClaimQuest(string questId)
        {
            var q = config.FindQuest(questId);
            return q != null && !IsQuestClaimed(questId) && QuestProgress(questId) >= q.target;
        }

        public int AdsRemainingToday => Math.Max(0, config.adDailyCap - (P.adsDate == Today ? P.adsWatchedToday : 0));

        public PassTierState GetPassTierState(int tier, PassTrack track)
        {
            if (P.claimedPass.Contains(EconomyRules.PassKey(tier, track))) return PassTierState.Claimed;
            if (Level < tier) return PassTierState.Locked;
            if (track == PassTrack.Premium && !P.premiumPass) return PassTierState.PremiumRequired;
            return PassTierState.Claimable;
        }

        // ---------- writes ----------
        public Task<EconomyResponse> ClaimDaily()
        {
            if (!CanClaimDaily) return Done(EconomyResponse.Fail(EconomyResult.AlreadyClaimed));
            int coins = config.dailyRewards[DailyIndex];
            P.coins += coins;
            P.dailyCount++;
            P.lastDailyDate = Today;
            return Commit(new EconomyResponse(EconomyResult.Ok, coins: coins));
        }

        public Task<EconomyResponse> ClaimQuest(string questId)
        {
            var q = config.FindQuest(questId);
            if (q == null) return Done(EconomyResponse.Fail(EconomyResult.UnknownItem));
            if (IsQuestClaimed(questId)) return Done(EconomyResponse.Fail(EconomyResult.AlreadyClaimed));
            if (QuestProgress(questId) < q.target) return Done(EconomyResponse.Fail(EconomyResult.NotReady));
            RollQuestsIfNewDay();
            P.claimedQuests.Add(questId);
            P.coins += q.rewardCoins;
            return Commit(new EconomyResponse(EconomyResult.Ok, coins: q.rewardCoins));
        }

        public Task<EconomyResponse> GrantAdReward()
        {
            if (AdsRemainingToday <= 0) return Done(EconomyResponse.Fail(EconomyResult.DailyCapReached));
            if (P.adsDate != Today) { P.adsDate = Today; P.adsWatchedToday = 0; }
            P.adsWatchedToday++;
            P.coins += config.adRewardCoins;
            return Commit(new EconomyResponse(EconomyResult.Ok, coins: config.adRewardCoins));
        }

        /// <summary>Buys an item and equips it (prototype behaviour).</summary>
        public Task<EconomyResponse> Buy(CosmeticKind kind, string id)
        {
            var item = config.Find(kind, id);
            if (item == null) return Done(EconomyResponse.Fail(EconomyResult.UnknownItem));
            if (Owns(kind, id)) return Done(EconomyResponse.Fail(EconomyResult.AlreadyOwned));
            if (P.coins < item.price) return Done(EconomyResponse.Fail(EconomyResult.NotEnoughCoins));
            P.coins -= item.price;
            Owned(kind).Add(id);
            SetEquipped(kind, id);
            return Commit(new EconomyResponse(EconomyResult.Ok, coins: -item.price));
        }

        public Task<EconomyResponse> Equip(CosmeticKind kind, string id)
        {
            if (config.Find(kind, id) == null) return Done(EconomyResponse.Fail(EconomyResult.UnknownItem));
            if (!Owns(kind, id)) return Done(EconomyResponse.Fail(EconomyResult.NotOwned));
            SetEquipped(kind, id);
            return Commit(new EconomyResponse(EconomyResult.Ok));
        }

        public Task<EconomyResponse> ClaimPassTier(int tier, PassTrack track)
        {
            if (tier < 1 || tier > config.passTiers.Length) return Done(EconomyResponse.Fail(EconomyResult.InvalidInput));
            switch (GetPassTierState(tier, track))
            {
                case PassTierState.Claimed: return Done(EconomyResponse.Fail(EconomyResult.AlreadyClaimed));
                case PassTierState.Locked: return Done(EconomyResponse.Fail(EconomyResult.LevelTooLow));
                case PassTierState.PremiumRequired: return Done(EconomyResponse.Fail(EconomyResult.PremiumRequired));
            }
            var def = config.passTiers[tier - 1];
            var reward = track == PassTrack.Free ? def.free : def.premium;
            P.claimedPass.Add(EconomyRules.PassKey(tier, track));
            Grant(reward);
            int coins = reward.kind == RewardKind.Coins ? reward.amount : 0;
            int gems = reward.kind == RewardKind.Gems ? reward.amount : 0;
            return Commit(new EconomyResponse(EconomyResult.Ok, coins: coins, gems: gems, granted: reward));
        }

        public Task<EconomyResponse> UnlockPremiumPass()
        {
            if (P.premiumPass) return Done(EconomyResponse.Fail(EconomyResult.AlreadyOwned));
            if (P.gems < config.premiumPassGems) return Done(EconomyResponse.Fail(EconomyResult.NotEnoughGems));
            P.gems -= config.premiumPassGems;
            P.premiumPass = true;
            return Commit(new EconomyResponse(EconomyResult.Ok, gems: -config.premiumPassGems));
        }

        // ---------- ads bonuses, spin, bundles, purchases ----------
        public int LastMatchCoins => P.lastMatchCoins;
        public bool CanDoubleMatchReward => P.lastMatchCoins > 0 && !P.lastMatchDoubled && AdsRemainingToday > 0;

        public Task<EconomyResponse> DoubleMatchReward()
        {
            if (!CanDoubleMatchReward) return Done(EconomyResponse.Fail(P.lastMatchDoubled ? EconomyResult.AlreadyClaimed : EconomyResult.DailyCapReached));
            UseAdSlot();
            P.lastMatchDoubled = true;
            P.coins += P.lastMatchCoins;
            return Commit(new EconomyResponse(EconomyResult.Ok, coins: P.lastMatchCoins));
        }

        public Task<EconomyResponse> Spin()
        {
            if (AdsRemainingToday <= 0) return Done(EconomyResponse.Fail(EconomyResult.DailyCapReached));
            var prize = EconomyRules.PickSpinPrize(config, spinRng.NextDouble());
            UseAdSlot();
            var reward = new Reward { kind = prize.kind, amount = prize.amount, itemId = prize.itemId };
            bool dup = (prize.kind == RewardKind.Skin && P.ownedSkins.Contains(prize.itemId)) ||
                       (prize.kind == RewardKind.Trail && P.ownedTrails.Contains(prize.itemId));
            if (dup) reward = Reward.Coins(config.spinDuplicateCoins);
            Grant(reward);
            return Commit(new EconomyResponse(EconomyResult.Ok,
                coins: reward.kind == RewardKind.Coins ? reward.amount : 0,
                gems: reward.kind == RewardKind.Gems ? reward.amount : 0, granted: reward));
        }

        readonly System.Random spinRng = new System.Random();

        public bool OwnsBundle(string bundleId) => P.ownedBundles.Contains(bundleId);

        public bool BundleAvailable(string bundleId)
        {
            var b = config.FindBundle(bundleId);
            return b != null && !OwnsBundle(bundleId) && string.CompareOrdinal(Today, b.endDate) <= 0;
        }

        public Task<EconomyResponse> BuyBundle(string bundleId)
        {
            var b = config.FindBundle(bundleId);
            if (b == null) return Done(EconomyResponse.Fail(EconomyResult.UnknownItem));
            if (OwnsBundle(bundleId)) return Done(EconomyResponse.Fail(EconomyResult.AlreadyOwned));
            if (string.CompareOrdinal(Today, b.endDate) > 0) return Done(EconomyResponse.Fail(EconomyResult.NotReady));
            if (P.coins < b.price) return Done(EconomyResponse.Fail(EconomyResult.NotEnoughCoins));
            P.coins -= b.price;
            P.ownedBundles.Add(bundleId);
            Grant(Reward.Skin(b.skinId));
            Grant(Reward.Trail(b.trailId));
            P.skin = b.skinId;
            P.trail = b.trailId;
            return Commit(new EconomyResponse(EconomyResult.Ok, coins: -b.price));
        }

        /// <summary>Purchases are verified by the server; offline there is nothing to verify against.</summary>
        public Task<EconomyResponse> VerifyPurchase(string productId, string purchaseToken) =>
            Done(EconomyResponse.Fail(EconomyResult.Offline));

        // ---------- tutorial progress (local only) ----------
        public int TutorialStep => data.tutorialStep;

        public void SetTutorialStep(int step)
        {
            if (step <= data.tutorialStep) return;
            data.tutorialStep = step;
            Persist();
        }

        // ---------- interstitial bookkeeping (local only, never synced) ----------
        public int DaysSinceFirstPlay
        {
            get
            {
                if (!DateTime.TryParse(data.firstPlayDate, out var first)) return 0;
                return Math.Max(0, (clock.Now.Date - first.Date).Days);
            }
        }

        public bool InterstitialDue(int matchesPlayed) =>
            InterstitialPolicy.ShouldShow(matchesPlayed, DaysSinceFirstPlay, data.interstitialShownAtMatch, config);

        public void MarkInterstitialShown(int matchesPlayed)
        {
            data.interstitialShownAtMatch = matchesPlayed;
            Persist();
        }

        void UseAdSlot()
        {
            if (P.adsDate != Today) { P.adsDate = Today; P.adsWatchedToday = 0; }
            P.adsWatchedToday++;
        }

        public Task<EconomyResponse> SubmitMatchResult(MatchResultInput input)
        {
            // Same sanity checks the server will do (Build Guide section 9).
            if (input.Placement < 1 || input.Placement > config.matchPlacementCoins.Length ||
                input.RoundsPlayed < 1 || input.RoundWins < 0 || input.RoundWins > input.RoundsPlayed ||
                input.ItemsCollected < 0)
                return Done(EconomyResponse.Fail(EconomyResult.InvalidInput));

            var reward = EconomyRules.ForMatch(config, input.Placement, input.RoundWins);
            int levelBefore = Level;
            P.coins += reward.Coins;
            P.gems += reward.Gems;
            P.xp += reward.Xp;
            P.matchesPlayed++;
            P.roundsWon += input.RoundWins;
            P.itemsCollected += input.ItemsCollected;
            P.lastMatchCoins = reward.Coins;
            P.lastMatchDoubled = false;
            RollQuestsIfNewDay();
            P.questMatches++;
            P.questRoundsWon += input.RoundWins;
            P.questItems += input.ItemsCollected;
            return Commit(new EconomyResponse(EconomyResult.Ok, reward.Coins, reward.Gems, reward.Xp,
                levelBefore: levelBefore, levelAfter: Level));
        }

        /// <summary>Clears progress (Settings → Reset). Settings are kept (the prototype also reset them).</summary>
        public Task ResetProgress()
        {
            data.profile = NewProfile();
            Persist();
            Changed?.Invoke();
            return Task.CompletedTask;
        }

        // ---------- internals ----------
        void RollQuestsIfNewDay()
        {
            if (!QuestsStale) return;
            P.questDate = Today;
            P.questMatches = 0;
            P.questRoundsWon = 0;
            P.questItems = 0;
            P.claimedQuests.Clear();
        }

        List<string> Owned(CosmeticKind kind) => kind == CosmeticKind.Skin ? P.ownedSkins : P.ownedTrails;

        void SetEquipped(CosmeticKind kind, string id)
        {
            if (kind == CosmeticKind.Skin) P.skin = id; else P.trail = id;
        }

        void Grant(Reward r)
        {
            switch (r.kind)
            {
                case RewardKind.Coins: P.coins += r.amount; break;
                case RewardKind.Gems: P.gems += r.amount; break;
                case RewardKind.Skin: if (!P.ownedSkins.Contains(r.itemId)) P.ownedSkins.Add(r.itemId); break;
                case RewardKind.Trail: if (!P.ownedTrails.Contains(r.itemId)) P.ownedTrails.Add(r.itemId); break;
            }
        }

        PlayerProfile NewProfile()
        {
            string skin = config.DefaultItem(CosmeticKind.Skin), trail = config.DefaultItem(CosmeticKind.Trail);
            return new PlayerProfile
            {
                coins = config.startCoins,
                gems = config.startGems,
                xp = config.startXp,
                skin = skin,
                trail = trail,
                ownedSkins = new List<string> { skin },
                ownedTrails = new List<string> { trail },
            };
        }

        SaveData Load()
        {
            SaveData loaded = null;
            if (store.TryLoad(out string json))
            {
                try { loaded = JsonUtility.FromJson<SaveData>(json); }
                catch (Exception e) { Debug.LogWarning("[PartyRoyale] Save file unreadable, starting fresh: " + e.Message); }
            }
            if (loaded == null || loaded.profile == null || string.IsNullOrEmpty(loaded.profile.skin))
                loaded = new SaveData { profile = NewProfile(), settings = loaded?.settings ?? new GameSettingsData() };
            Repair(loaded);
            return loaded;
        }

        void Repair(SaveData d)
        {
            var p = d.profile;
            p.ownedSkins ??= new List<string>();
            p.ownedTrails ??= new List<string>();
            p.claimedPass ??= new List<string>();
            p.claimedQuests ??= new List<string>();
            p.lastDailyDate ??= "";
            p.adsDate ??= "";
            p.questDate ??= "";
            p.friendCodes ??= new List<string>();
            if (!FriendCode.IsValid(p.friendCode))
            {
                p.friendCode = FriendCode.Generate(new System.Random());
                needsSave = true;
            }
            string skin = config.DefaultItem(CosmeticKind.Skin), trail = config.DefaultItem(CosmeticKind.Trail);
            if (!p.ownedSkins.Contains(skin)) p.ownedSkins.Insert(0, skin);
            if (!p.ownedTrails.Contains(trail)) p.ownedTrails.Insert(0, trail);
            if (!p.ownedSkins.Contains(p.skin)) p.skin = skin;
            if (!p.ownedTrails.Contains(p.trail)) p.trail = trail;
            p.ownedBundles ??= new List<string>();
            d.settings ??= new GameSettingsData();
            if (string.IsNullOrEmpty(d.firstPlayDate)) { d.firstPlayDate = clock.Now.ToString("yyyy-MM-dd"); needsSave = true; }
            d.version = SaveData.CurrentVersion;
        }

        void Persist() => store.Save(JsonUtility.ToJson(data));

        Task<EconomyResponse> Commit(EconomyResponse r)
        {
            Persist();
            Changed?.Invoke();
            return Task.FromResult(r);
        }

        static Task<EconomyResponse> Done(EconomyResponse r) => Task.FromResult(r);
    }
}
