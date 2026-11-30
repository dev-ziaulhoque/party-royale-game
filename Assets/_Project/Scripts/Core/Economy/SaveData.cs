using System;
using System.Collections.Generic;

namespace PartyRoyale.Core
{
    public enum Language { English, Bangla }

    public enum QualityTier { Low, Med, High }

    /// <summary>Player economy and progress (prototype DEF). Serialized with JsonUtility.</summary>
    [Serializable]
    public class PlayerProfile
    {
        public int coins;
        public int gems;
        public int xp;
        public string skin;
        public string trail;
        public List<string> ownedSkins = new List<string>();
        public List<string> ownedTrails = new List<string>();
        /// <summary>Claimed pass cells, "f3" = free tier 3, "p3" = premium tier 3 (prototype keys).</summary>
        public List<string> claimedPass = new List<string>();
        public bool premiumPass;

        /// <summary>Number of daily rewards ever claimed; the next reward is dailyRewards[dailyCount % 7].</summary>
        public int dailyCount;
        public string lastDailyDate = "";

        // Lifetime stats (never reset by the daily quest rollover).
        public int matchesPlayed;
        public int roundsWon;
        public int itemsCollected;

        // Today's quest progress (prototype S.q), reset when the local date changes.
        public string questDate = "";
        public int questMatches;
        public int questRoundsWon;
        public int questItems;
        public List<string> claimedQuests = new List<string>();

        public int adsWatchedToday;
        public string adsDate = "";

        /// <summary>Coins from the last finished match and whether the "double it" ad bonus was taken.</summary>
        public int lastMatchCoins;
        public bool lastMatchDoubled = true;
        public List<string> ownedBundles = new List<string>();

        /// <summary>Your 6-character friend code (generated on first run).</summary>
        public string friendCode = "";
        /// <summary>Codes you added; they become real friends once accounts exist (Phase 6).</summary>
        public List<string> friendCodes = new List<string>();
    }

    /// <summary>Settings saved with the profile (prototype DEF: lang, sound, quality, sens, fps).</summary>
    [Serializable]
    public class GameSettingsData
    {
        public const int MinSensitivity = 1;
        public const int MaxSensitivity = 10;

        public Language language = Language.English;
        public bool sound = true;
        public QualityTier quality = QualityTier.High;
        public int sensitivity = 5;
        public bool showFps;
        /// <summary>Target frame rate: 30 saves battery on low-end phones, 60 is smoother.</summary>
        public int frameRate = 60;
    }

    [Serializable]
    public class SaveData
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public PlayerProfile profile = new PlayerProfile();
        /// <summary>First time the game ran on this device (interstitials wait 14 days from here). Not part of the server profile.</summary>
        public string firstPlayDate = "";
        public int interstitialShownAtMatch;
        /// <summary>First-match tutorial: how many of its 3 tips were shown (3 = done).</summary>
        public int tutorialStep;
        public GameSettingsData settings = new GameSettingsData();
    }
}
