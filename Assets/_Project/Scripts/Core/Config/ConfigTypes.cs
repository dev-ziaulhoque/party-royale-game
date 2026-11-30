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
}
