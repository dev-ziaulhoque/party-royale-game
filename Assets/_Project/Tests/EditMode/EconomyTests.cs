using System;
using NUnit.Framework;
using PartyRoyale.Core;
using UnityEngine;

namespace PartyRoyale.Tests
{
    public class EconomyTests
    {
        sealed class FakeClock : IClock
        {
            public DateTime Now { get; set; } = new DateTime(2026, 11, 30, 10, 0, 0);
        }

        EconomyConfig config;
        InMemorySaveStore store;
        FakeClock clock;
        LocalEconomyService eco;

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<EconomyConfig>();
            store = new InMemorySaveStore();
            clock = new FakeClock();
            eco = new LocalEconomyService(config, store, clock);
        }

        [TearDown] public void TearDown() => UnityEngine.Object.DestroyImmediate(config);

        LocalEconomyService Reload() => new LocalEconomyService(config, store, clock);

        // ---------- rules ----------
        [Test]
        public void NewPlayer_StartsWithPrototypeDefaults()
        {
            Assert.AreEqual(300, eco.Coins);
            Assert.AreEqual(60, eco.Gems);
            Assert.AreEqual(40, eco.Xp);
            Assert.AreEqual(1, eco.Level);
            Assert.AreEqual("nila", eco.EquippedSkin);
            Assert.AreEqual("none", eco.EquippedTrail);
            Assert.IsTrue(eco.Owns(CosmeticKind.Skin, "nila"));
            Assert.IsFalse(eco.HasPremiumPass);
        }

        [TestCase(1, 0, 160, 65, 2)]
        [TestCase(2, 0, 110, 59, 0)]
        [TestCase(3, 1, 90, 53, 0)]
        [TestCase(4, 0, 60, 47, 0)]
        [TestCase(5, 0, 45, 41, 0)]
        [TestCase(6, 0, 30, 35, 0)]
        [TestCase(7, 0, 20, 29, 0)]
        [TestCase(8, 2, 30, 25, 0)]
        public void MatchReward_MatchesPrototypeFormula(int place, int wins, int coins, int xp, int gems)
        {
            var r = EconomyRules.ForMatch(config, place, wins);
            Assert.AreEqual(coins, r.Coins);
            Assert.AreEqual(xp, r.Xp);
            Assert.AreEqual(gems, r.Gems);
        }

        [Test]
        public void Level_Is_XpOver100_Plus1()
        {
            Assert.AreEqual(1, EconomyRules.LevelFor(0, 100));
            Assert.AreEqual(1, EconomyRules.LevelFor(99, 100));
            Assert.AreEqual(2, EconomyRules.LevelFor(100, 100));
            Assert.AreEqual(8, EconomyRules.LevelFor(745, 100));
            Assert.AreEqual(45, EconomyRules.XpIntoLevel(745, 100));
        }

        // ---------- match ----------
        [Test]
        public void SubmitMatchResult_GrantsReward_UpdatesQuestCounters_AndLevels()
        {
            var r = eco.SubmitMatchResult(new MatchResultInput(1, 2, 7, 3)).Result;
            Assert.IsTrue(r.Ok);
            Assert.AreEqual(180, r.Coins);
            Assert.AreEqual(300 + 180, eco.Coins);
            Assert.AreEqual(62, eco.Gems);
            Assert.AreEqual(105, eco.Xp);
            Assert.IsTrue(r.LeveledUp);
            Assert.AreEqual(2, eco.Level);
            Assert.AreEqual(1, eco.QuestProgress("play"));
            Assert.AreEqual(2, eco.QuestProgress("win"));
            Assert.AreEqual(7, eco.QuestProgress("item"));
        }

        [Test]
        public void SubmitMatchResult_RejectsImpossibleInput()
        {
            Assert.AreEqual(EconomyResult.InvalidInput, eco.SubmitMatchResult(new MatchResultInput(0, 0, 0, 3)).Result.Result);
            Assert.AreEqual(EconomyResult.InvalidInput, eco.SubmitMatchResult(new MatchResultInput(9, 0, 0, 3)).Result.Result);
            Assert.AreEqual(EconomyResult.InvalidInput, eco.SubmitMatchResult(new MatchResultInput(1, 4, 0, 3)).Result.Result);
            Assert.AreEqual(EconomyResult.InvalidInput, eco.SubmitMatchResult(new MatchResultInput(1, 0, -1, 3)).Result.Result);
            Assert.AreEqual(300, eco.Coins);
        }

        // ---------- daily ----------
        [Test]
        public void Daily_OncePerDay_CyclesSevenDays()
        {
            int[] expected = { 50, 60, 80, 100, 120, 150, 300, 50 };
            int total = 0;
            foreach (int coins in expected)
            {
                Assert.IsTrue(eco.CanClaimDaily);
                var r = eco.ClaimDaily().Result;
                Assert.AreEqual(coins, r.Coins);
                total += coins;
                Assert.AreEqual(EconomyResult.AlreadyClaimed, eco.ClaimDaily().Result.Result);
                clock.Now = clock.Now.AddDays(1);
            }
            Assert.AreEqual(300 + total, eco.Coins);
        }

        // ---------- quests ----------
        [Test]
        public void Quest_ClaimOnlyWhenDone_AndOnlyOnce()
        {
            Assert.AreEqual(EconomyResult.NotReady, eco.ClaimQuest("play").Result.Result);
            eco.SubmitMatchResult(new MatchResultInput(5, 0, 0, 3)).Wait();
            int before = eco.Coins;
            Assert.IsTrue(eco.CanClaimQuest("play"));
            Assert.AreEqual(60, eco.ClaimQuest("play").Result.Coins);
            Assert.AreEqual(before + 60, eco.Coins);
            Assert.AreEqual(EconomyResult.AlreadyClaimed, eco.ClaimQuest("play").Result.Result);
            Assert.AreEqual(EconomyResult.UnknownItem, eco.ClaimQuest("nope").Result.Result);
        }

        [Test]
        public void Quest_Items_NeedsTen()
        {
            eco.SubmitMatchResult(new MatchResultInput(5, 0, 9, 3)).Wait();
            Assert.IsFalse(eco.CanClaimQuest("item"));
            eco.SubmitMatchResult(new MatchResultInput(5, 0, 1, 3)).Wait();
            Assert.AreEqual(100, eco.ClaimQuest("item").Result.Coins);
        }

        [Test]
        public void Quests_ResetNextDay_LifetimeStatsKept()
        {
            eco.SubmitMatchResult(new MatchResultInput(1, 2, 6, 3)).Wait();
            Assert.IsTrue(eco.ClaimQuest("play").Result.Ok);
            Assert.IsTrue(eco.IsQuestClaimed("play"));

            clock.Now = clock.Now.AddDays(1);
            Assert.AreEqual(0, eco.QuestProgress("play"), "new day starts from zero");
            Assert.AreEqual(0, eco.QuestProgress("item"));
            Assert.IsFalse(eco.IsQuestClaimed("play"), "claims reset with the day");
            Assert.AreEqual(EconomyResult.NotReady, eco.ClaimQuest("play").Result.Result);
            Assert.AreEqual(1, eco.LifetimeMatchesPlayed);
            Assert.AreEqual(2, eco.LifetimeRoundsWon);
            Assert.AreEqual(6, eco.LifetimeItemsCollected);

            eco.SubmitMatchResult(new MatchResultInput(4, 0, 5, 3)).Wait();
            Assert.AreEqual(1, eco.QuestProgress("play"));
            Assert.AreEqual(5, eco.QuestProgress("item"), "yesterday's 6 items do not count");
            Assert.AreEqual(60, eco.ClaimQuest("play").Result.Coins, "claimable again today");
            Assert.AreEqual(2, eco.LifetimeMatchesPlayed);
            Assert.AreEqual(11, eco.LifetimeItemsCollected);

            var again = Reload();
            Assert.IsTrue(again.IsQuestClaimed("play"));
            Assert.AreEqual(5, again.QuestProgress("item"));
            Assert.AreEqual(11, again.LifetimeItemsCollected);
        }

        [Test]
        public void Quests_OneTime_WhenDailyResetOff()
        {
            config.questsResetDaily = false;
            eco.SubmitMatchResult(new MatchResultInput(1, 0, 0, 3)).Wait();
            eco.ClaimQuest("play").Wait();
            clock.Now = clock.Now.AddDays(3);
            Assert.IsTrue(eco.IsQuestClaimed("play"));
            Assert.AreEqual(1, eco.QuestProgress("play"));
        }

        // ---------- ads ----------
        [Test]
        public void Ads_FiftyCoins_CappedAtFivePerDay()
        {
            for (int i = 0; i < 5; i++) Assert.AreEqual(50, eco.GrantAdReward().Result.Coins);
            Assert.AreEqual(0, eco.AdsRemainingToday);
            Assert.AreEqual(EconomyResult.DailyCapReached, eco.GrantAdReward().Result.Result);
            Assert.AreEqual(550, eco.Coins);
            clock.Now = clock.Now.AddDays(1);
            Assert.AreEqual(5, eco.AdsRemainingToday);
            Assert.IsTrue(eco.GrantAdReward().Result.Ok);
        }

        // ---------- shop ----------
        [Test]
        public void Buy_DeductsCoins_AndEquips()
        {
            var r = eco.Buy(CosmeticKind.Skin, "lal").Result;
            Assert.IsTrue(r.Ok);
            Assert.AreEqual(100, eco.Coins);
            Assert.IsTrue(eco.Owns(CosmeticKind.Skin, "lal"));
            Assert.AreEqual("lal", eco.EquippedSkin);
            Assert.AreEqual(EconomyResult.AlreadyOwned, eco.Buy(CosmeticKind.Skin, "lal").Result.Result);
        }

        [Test]
        public void Buy_FailsWithoutEnoughCoins()
        {
            Assert.AreEqual(EconomyResult.NotEnoughCoins, eco.Buy(CosmeticKind.Skin, "shona").Result.Result);
            Assert.AreEqual(300, eco.Coins);
            Assert.AreEqual(EconomyResult.UnknownItem, eco.Buy(CosmeticKind.Trail, "rainbow").Result.Result);
        }

        [Test]
        public void Equip_OnlyOwnedItems()
        {
            Assert.AreEqual(EconomyResult.NotOwned, eco.Equip(CosmeticKind.Trail, "fire").Result.Result);
            eco.Buy(CosmeticKind.Trail, "fire").Wait();
            Assert.IsTrue(eco.Equip(CosmeticKind.Trail, "none").Result.Ok);
            Assert.AreEqual("none", eco.EquippedTrail);
        }

        [Test]
        public void Prices_MatchPrototype()
        {
            Assert.AreEqual(200, config.Find(CosmeticKind.Skin, "sobuj").price);
            Assert.AreEqual(350, config.Find(CosmeticKind.Skin, "beguni").price);
            Assert.AreEqual(500, config.Find(CosmeticKind.Skin, "golap").price);
            Assert.AreEqual(800, config.Find(CosmeticKind.Skin, "kalo").price);
            Assert.AreEqual(1200, config.Find(CosmeticKind.Skin, "shona").price);
            Assert.AreEqual(300, config.Find(CosmeticKind.Trail, "mint").price);
            Assert.AreEqual(600, config.Find(CosmeticKind.Trail, "sky").price);
        }

        // ---------- pass ----------
        [Test]
        public void Pass_TierLockedUntilLevel_PremiumNeedsUnlock()
        {
            Assert.AreEqual(PassTierState.Claimable, eco.GetPassTierState(1, PassTrack.Free));
            Assert.AreEqual(PassTierState.PremiumRequired, eco.GetPassTierState(1, PassTrack.Premium));
            Assert.AreEqual(PassTierState.Locked, eco.GetPassTierState(2, PassTrack.Free));
            Assert.AreEqual(EconomyResult.LevelTooLow, eco.ClaimPassTier(2, PassTrack.Free).Result.Result);
            Assert.AreEqual(EconomyResult.PremiumRequired, eco.ClaimPassTier(1, PassTrack.Premium).Result.Result);

            var r = eco.ClaimPassTier(1, PassTrack.Free).Result;
            Assert.AreEqual(50, r.Coins);
            Assert.AreEqual(350, eco.Coins);
            Assert.AreEqual(EconomyResult.AlreadyClaimed, eco.ClaimPassTier(1, PassTrack.Free).Result.Result);
        }

        [Test]
        public void Pass_Premium_Costs50Gems_AndGrantsItems()
        {
            Assert.IsTrue(eco.UnlockPremiumPass().Result.Ok);
            Assert.AreEqual(10, eco.Gems);
            Assert.AreEqual(EconomyResult.AlreadyOwned, eco.UnlockPremiumPass().Result.Result);

            eco.SubmitMatchResult(new MatchResultInput(1, 3, 0, 3)).Wait(); // 40 + 65 = 105 xp -> level 2
            var r = eco.ClaimPassTier(2, PassTrack.Premium).Result;
            Assert.IsTrue(r.Ok);
            Assert.AreEqual(RewardKind.Skin, r.Granted.kind);
            Assert.IsTrue(eco.Owns(CosmeticKind.Skin, "beguni"));
            Assert.AreEqual("nila", eco.EquippedSkin, "pass rewards are not auto-equipped");
        }

        [Test]
        public void Pass_Premium_NeedsGems()
        {
            config.startGems = 10;
            eco.ResetProgress().Wait();
            Assert.AreEqual(EconomyResult.NotEnoughGems, eco.UnlockPremiumPass().Result.Result);
            Assert.IsFalse(eco.HasPremiumPass);
        }

        [Test]
        public void PassTiers_MatchPrototype()
        {
            Assert.AreEqual(8, config.passTiers.Length);
            Assert.AreEqual(RewardKind.Trail, config.passTiers[2].free.kind);
            Assert.AreEqual("mint", config.passTiers[2].free.itemId);
            Assert.AreEqual(RewardKind.Gems, config.passTiers[4].free.kind);
            Assert.AreEqual(5, config.passTiers[4].free.amount);
            Assert.AreEqual("shona", config.passTiers[7].premium.itemId);
            Assert.AreEqual(10, config.passTiers[6].premium.amount);
        }

        // ---------- persistence ----------
        [Test]
        public void Progress_SurvivesReload()
        {
            eco.Buy(CosmeticKind.Skin, "lal").Wait();
            eco.ClaimDaily().Wait();
            eco.SubmitMatchResult(new MatchResultInput(2, 1, 3, 3)).Wait();
            eco.Settings.sound = false;
            eco.Settings.sensitivity = 42;
            eco.SaveSettings();

            var again = Reload();
            Assert.AreEqual(eco.Coins, again.Coins);
            Assert.AreEqual(eco.Xp, again.Xp);
            Assert.AreEqual("lal", again.EquippedSkin);
            Assert.IsFalse(again.CanClaimDaily);
            Assert.AreEqual(1, again.QuestProgress("win"));
            Assert.IsFalse(again.Settings.sound);
            Assert.AreEqual(GameSettingsData.MaxSensitivity, again.Settings.sensitivity);
        }

        [Test]
        public void CorruptSave_StartsFresh()
        {
            store.Json = "{not json";
            var fresh = Reload();
            Assert.AreEqual(300, fresh.Coins);
        }

        [Test]
        public void Reset_RestoresDefaults_KeepsSettings()
        {
            eco.Buy(CosmeticKind.Skin, "lal").Wait();
            eco.Settings.showFps = true;
            eco.SaveSettings();
            eco.ResetProgress().Wait();
            Assert.AreEqual(300, eco.Coins);
            Assert.AreEqual("nila", eco.EquippedSkin);
            Assert.IsFalse(eco.Owns(CosmeticKind.Skin, "lal"));
            Assert.IsTrue(eco.Settings.showFps);
        }

        [Test]
        public void Changed_FiresOnSuccessfulWrites()
        {
            int n = 0;
            eco.Changed += () => n++;
            eco.Buy(CosmeticKind.Skin, "shona").Wait(); // fails
            Assert.AreEqual(0, n);
            eco.Buy(CosmeticKind.Skin, "lal").Wait();
            Assert.AreEqual(1, n);
        }

        [Test]
        public void Localization_EnglishWithKeyFallback()
        {
            var table = ScriptableObject.CreateInstance<LocalizationTable>();
            var loc = new Localization(table);
            Assert.AreEqual("Play", loc.Get("play"));
            Assert.AreEqual("Rickshaw race", loc.Get(Localization.MiniGameKey(MiniGameId.Race)));
            Assert.AreEqual("missing.key", loc.Get("missing.key"));
            loc.SetLanguage(Language.Bangla);
            Assert.AreEqual("Play", loc.Get("play"), "Bangla is disabled until verified");
            UnityEngine.Object.DestroyImmediate(table);
        }
    }
}
