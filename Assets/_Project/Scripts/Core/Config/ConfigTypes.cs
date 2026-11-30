using System;

namespace PartyRoyale.Core
{
    public enum RewardKind { Coins, Gems, Skin, Trail }

    public enum CosmeticKind { Skin, Trail }

    /// <summary>What a quest counts. Progress is the lifetime counter of that kind (as in the prototype).</summary>
    public enum QuestType { PlayMatches, WinRounds, CollectItems }

    public enum PassTrack { Free, Premium }

    [Serializable]
    public class Reward
    {
        public RewardKind kind;
        public int amount;
        public string itemId;

        public static Reward Coins(int n) => new Reward { kind = RewardKind.Coins, amount = n };
        public static Reward Gems(int n) => new Reward { kind = RewardKind.Gems, amount = n };
        public static Reward Skin(string id) => new Reward { kind = RewardKind.Skin, itemId = id };
        public static Reward Trail(string id) => new Reward { kind = RewardKind.Trail, itemId = id };
    }

    [Serializable]
    public class CosmeticDef
    {
        public string id;
        public string displayName;
        public string colorHex;
        public int price;

        public CosmeticDef() { }
        public CosmeticDef(string id, string displayName, string colorHex, int price)
        {
            this.id = id; this.displayName = displayName; this.colorHex = colorHex; this.price = price;
        }
    }

    [Serializable]
    public class QuestDef
    {
        public string id;
        public string titleKey;
        public QuestType type;
        public int target;
        public int rewardCoins;

        public QuestDef() { }
        public QuestDef(string id, string titleKey, QuestType type, int target, int rewardCoins)
        {
            this.id = id; this.titleKey = titleKey; this.type = type; this.target = target; this.rewardCoins = rewardCoins;
        }
    }

    [Serializable]
    public class PassTierDef
    {
        public Reward free;
        public Reward premium;

        public PassTierDef() { }
        public PassTierDef(Reward free, Reward premium) { this.free = free; this.premium = premium; }
    }

    [Serializable]
    public class SpinPrize
    {
        public RewardKind kind;
        public int amount;
        public string itemId;
        public int weight = 1;

        public SpinPrize() { }
        public SpinPrize(RewardKind kind, int amount, string itemId, int weight)
        {
            this.kind = kind; this.amount = amount; this.itemId = itemId; this.weight = weight;
        }
    }

    /// <summary>Limited-time shop bundle: a skin and a trail together for less than their separate price.</summary>
    [Serializable]
    public class BundleDef
    {
        public string id;
        public string titleKey;
        public string skinId;
        public string trailId;
        public int price;
        /// <summary>Last day the bundle can be bought, yyyy-MM-dd (Dhaka time online, local offline).</summary>
        public string endDate;

        public BundleDef() { }
        public BundleDef(string id, string titleKey, string skinId, string trailId, int price, string endDate)
        {
            this.id = id; this.titleKey = titleKey; this.skinId = skinId; this.trailId = trailId; this.price = price; this.endDate = endDate;
        }
    }

    /// <summary>Google Play product → what the server grants after verifying the purchase.</summary>
    [Serializable]
    public class IapProductDef
    {
        public string id;
        public int gems;
        public bool premiumPass;

        public IapProductDef() { }
        public IapProductDef(string id, int gems, bool premiumPass) { this.id = id; this.gems = gems; this.premiumPass = premiumPass; }
    }
}
