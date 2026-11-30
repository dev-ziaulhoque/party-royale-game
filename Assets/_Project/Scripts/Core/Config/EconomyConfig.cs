using UnityEngine;

namespace PartyRoyale.Core
{
    /// <summary>
    /// All economy numbers. Defaults are the prototype values (reference/index.html: DEF, SKINS, TRAILS,
    /// PASS, DAILY, QUESTS, finishMatch). Tune them in Assets/_Project/Config/EconomyConfig.asset.
    /// </summary>
    [CreateAssetMenu(menuName = "PartyRoyale/Economy Config", fileName = "EconomyConfig")]
    public class EconomyConfig : ScriptableObject
    {
        [Header("New player")]
        public int startCoins = 300;
        public int startGems = 60;
        public int startXp = 40;

        [Header("Match rewards (index = placement - 1)")]
        public int[] matchPlacementCoins = { 160, 110, 80, 60, 45, 30, 20, 10 };
        public int roundWinCoins = 10;
        public int xpForFirstPlace = 65;
        public int xpLostPerPlace = 6;
        public int xpMinimum = 25;
        public int xpPerLevel = 100;
        public int gemsForMatchWin = 2;

        [Header("Daily reward cycle (coins)")]
        public int[] dailyRewards = { 50, 60, 80, 100, 120, 150, 300 };

        [Header("Rewarded ads")]
        public int adRewardCoins = 50;
        public int adDailyCap = 5;

        [Header("Interstitial ads (Build Guide section 10)")]
        [Tooltip("Show one every N finished matches...")]
        public int interstitialEveryMatches = 3;
        [Tooltip("...but never during the first days after install.")]
        public int interstitialGraceDays = 14;

        [Header("Free spin (watch a rewarded ad)")]
        public int spinDuplicateCoins = 100;
        public SpinPrize[] spinTable =
        {
            new SpinPrize(RewardKind.Coins, 50, "", 35),
            new SpinPrize(RewardKind.Coins, 100, "", 30),
            new SpinPrize(RewardKind.Coins, 200, "", 10),
            new SpinPrize(RewardKind.Gems, 2, "", 15),
            new SpinPrize(RewardKind.Skin, 0, "lal", 5),
            new SpinPrize(RewardKind.Trail, 0, "mint", 5),
        };

        [Header("Limited-time bundles")]
        public BundleDef[] bundles =
        {
            new BundleDef("starter", "bundle.starter", "golap", "star", 900, "2027-01-31"),
        };

        [Header("Google Play products (ids must match the Play Console)")]
        public IapProductDef[] iapProducts =
        {
            new IapProductDef("gems_20", 20, false),
            new IapProductDef("gems_60", 60, false),
            new IapProductDef("gems_150", 150, false),
            new IapProductDef("premium_pass_s1", 0, true),
        };

        [Header("Quests (progress and claims reset every local day when true)")]
        public bool questsResetDaily = true;
        public QuestDef[] quests =
        {
            new QuestDef("play", "quest.play", QuestType.PlayMatches, 1, 60),
            new QuestDef("win", "quest.win", QuestType.WinRounds, 1, 80),
            new QuestDef("item", "quest.item", QuestType.CollectItems, 10, 100),
        };

        [Header("Shop")]
        public CosmeticDef[] skins =
        {
            new CosmeticDef("nila", "Nila", "#2F7DE1", 0),
            new CosmeticDef("lal", "Lal", "#E5484D", 200),
            new CosmeticDef("sobuj", "Sobuj", "#14A37F", 200),
            new CosmeticDef("holud", "Holud", "#F5B82E", 350),
            new CosmeticDef("beguni", "Beguni", "#8E5BD6", 350),
            new CosmeticDef("golap", "Golap", "#E2559A", 500),
            new CosmeticDef("kalo", "Kalo", "#2B3138", 800),
            new CosmeticDef("shona", "Shona", "#D9A21B", 1200),
        };
        public CosmeticDef[] trails =
        {
            new CosmeticDef("none", "None", "#8CA4AC", 0),
            new CosmeticDef("fire", "Fire", "#F2542D", 300),
            new CosmeticDef("mint", "Mint", "#2FD0A0", 300),
            new CosmeticDef("star", "Star", "#F5B82E", 600),
            new CosmeticDef("sky", "Sky", "#5CB3FF", 600),
        };
        /// <summary>Gem pack sizes. Prices come from Google Play in Phase 7.</summary>
        public int[] gemPacks = { 20, 60, 150 };

        [Header("Season banner")]
        [Tooltip("Localization key of the season name.")]
        public string seasonNameKey = "season";
        [Tooltip("Featured mini-game shown on the Home banner (prototype: Bazar rush).")]
        public MiniGameId seasonFeatured = MiniGameId.Bazar;
        [Tooltip("Last day of the season, yyyy-MM-dd (local). Home shows the days left.")]
        public string seasonEndDate = "2026-12-24";

        [Header("Season pass (tier n unlocks at level n)")]
        public int premiumPassGems = 50;
        public PassTierDef[] passTiers =
        {
            new PassTierDef(Reward.Coins(50), Reward.Coins(100)),
            new PassTierDef(Reward.Coins(80), Reward.Skin("beguni")),
            new PassTierDef(Reward.Trail("mint"), Reward.Coins(150)),
            new PassTierDef(Reward.Coins(100), Reward.Trail("star")),
            new PassTierDef(Reward.Gems(5), Reward.Coins(200)),
            new PassTierDef(Reward.Coins(150), Reward.Skin("golap")),
            new PassTierDef(Reward.Coins(200), Reward.Gems(10)),
            new PassTierDef(Reward.Skin("sobuj"), Reward.Skin("shona")),
        };

        public CosmeticDef[] Catalog(CosmeticKind kind) => kind == CosmeticKind.Skin ? skins : trails;

        public CosmeticDef Find(CosmeticKind kind, string id)
        {
            foreach (var c in Catalog(kind))
                if (c.id == id) return c;
            return null;
        }

        public BundleDef FindBundle(string id)
        {
            foreach (var b in bundles) if (b.id == id) return b;
            return null;
        }

        public IapProductDef FindProduct(string id)
        {
            foreach (var p in iapProducts) if (p.id == id) return p;
            return null;
        }

        public QuestDef FindQuest(string id)
        {
            foreach (var q in quests)
                if (q.id == id) return q;
            return null;
        }

        /// <summary>The first catalog entry is the free default (prototype: "nila" skin, "none" trail).</summary>
        public string DefaultItem(CosmeticKind kind) => Catalog(kind)[0].id;
    }
}
