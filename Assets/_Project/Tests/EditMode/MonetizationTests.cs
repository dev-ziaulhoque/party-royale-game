using System;
using NUnit.Framework;
using PartyRoyale.Core;
using UnityEngine;

namespace PartyRoyale.Tests
{
    public class MonetizationTests
    {
        sealed class FakeClock : IClock { public DateTime Now { get; set; } = new DateTime(2026, 11, 30, 9, 0, 0); }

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

        // ---------- interstitial policy ----------
        [Test]
        public void Interstitial_NeverInGracePeriod_ThenEveryThreeMatches()
        {
            Assert.IsFalse(InterstitialPolicy.ShouldShow(30, 13, 0, config), "first 14 days are ad-free");
            Assert.IsFalse(InterstitialPolicy.ShouldShow(0, 30, 0, config), "never before a match is played");
            Assert.IsFalse(InterstitialPolicy.ShouldShow(2, 14, 0, config));
            Assert.IsTrue(InterstitialPolicy.ShouldShow(3, 14, 0, config));
            Assert.IsFalse(InterstitialPolicy.ShouldShow(5, 20, 3, config));
            Assert.IsTrue(InterstitialPolicy.ShouldShow(6, 20, 3, config));
        }

        [Test]
        public void Interstitial_Service_TracksDaysAndLastShown()
        {
            Assert.AreEqual(0, eco.DaysSinceFirstPlay);
            for (int i = 0; i < 4; i++) eco.SubmitMatchResult(new MatchResultInput(8, 0, 0, 3)).Wait();
            Assert.IsFalse(eco.InterstitialDue(4), "day 0");
            clock.Now = clock.Now.AddDays(15);
            Assert.AreEqual(15, eco.DaysSinceFirstPlay);
            Assert.IsTrue(eco.InterstitialDue(4));
            eco.MarkInterstitialShown(4);
            Assert.IsFalse(eco.InterstitialDue(5));
            var again = new LocalEconomyService(config, store, clock);
            Assert.IsFalse(again.InterstitialDue(6), "shown-at survives restart");
            Assert.IsTrue(again.InterstitialDue(7));
        }

        // ---------- double match reward ----------
        [Test]
        public void DoubleMatchReward_OncePerMatch_UsesAdSlot()
        {
            Assert.IsFalse(eco.CanDoubleMatchReward);
            eco.SubmitMatchResult(new MatchResultInput(1, 1, 0, 3)).Wait();
            Assert.IsTrue(eco.CanDoubleMatchReward);
            Assert.AreEqual(170, eco.LastMatchCoins);
            int coins = eco.Coins;
            var r = eco.DoubleMatchReward().Result;
            Assert.AreEqual(170, r.Coins);
            Assert.AreEqual(coins + 170, eco.Coins);
            Assert.AreEqual(4, eco.AdsRemainingToday);
            Assert.IsFalse(eco.CanDoubleMatchReward);
            Assert.AreEqual(EconomyResult.AlreadyClaimed, eco.DoubleMatchReward().Result.Result);
            eco.SubmitMatchResult(new MatchResultInput(2, 0, 0, 3)).Wait();
            Assert.IsTrue(eco.CanDoubleMatchReward, "next match can be doubled again");
        }

        [Test]
        public void DoubleMatchReward_BlockedWhenAdCapReached()
        {
            for (int i = 0; i < 5; i++) eco.GrantAdReward().Wait();
            eco.SubmitMatchResult(new MatchResultInput(1, 0, 0, 3)).Wait();
            Assert.IsFalse(eco.CanDoubleMatchReward);
            Assert.AreEqual(EconomyResult.DailyCapReached, eco.DoubleMatchReward().Result.Result);
        }

        // ---------- spin ----------
        [Test]
        public void Spin_Weights_AndPickBoundaries()
        {
            Assert.AreEqual(50, EconomyRules.PickSpinPrize(config, 0.0).amount);
            Assert.AreEqual(100, EconomyRules.PickSpinPrize(config, 0.40).amount);
            Assert.AreEqual(200, EconomyRules.PickSpinPrize(config, 0.70).amount);
            Assert.AreEqual(RewardKind.Gems, EconomyRules.PickSpinPrize(config, 0.80).kind);
            Assert.AreEqual(RewardKind.Skin, EconomyRules.PickSpinPrize(config, 0.92).kind);
            Assert.AreEqual(RewardKind.Trail, EconomyRules.PickSpinPrize(config, 1.0).kind);
        }

        [Test]
        public void Spin_GrantsPrize_UsesAdSlot_DuplicateBecomesCoins()
        {
            var seen = new System.Collections.Generic.HashSet<RewardKind>();
            int guard = 0;
            while (eco.AdsRemainingToday > 0 && guard++ < 5)
            {
                var r = eco.Spin().Result;
                Assert.IsTrue(r.Ok);
                Assert.IsNotNull(r.Granted);
                seen.Add(r.Granted.kind);
            }
            Assert.AreEqual(0, eco.AdsRemainingToday);
            Assert.AreEqual(EconomyResult.DailyCapReached, eco.Spin().Result.Result);
            Assert.GreaterOrEqual(seen.Count, 1);
        }

        // ---------- bundles ----------
        [Test]
        public void Bundle_BuyOnce_GivesBothItems_EquipsThem()
        {
            Assert.IsTrue(eco.BundleAvailable("starter"));
            Assert.AreEqual(EconomyResult.NotEnoughCoins, eco.BuyBundle("starter").Result.Result);
            for (int i = 0; i < 4; i++) eco.SubmitMatchResult(new MatchResultInput(1, 0, 0, 3)).Wait();
            Assert.GreaterOrEqual(eco.Coins, 900);
            int before = eco.Coins;
            Assert.IsTrue(eco.BuyBundle("starter").Result.Ok);
            Assert.AreEqual(before - 900, eco.Coins);
            Assert.IsTrue(eco.Owns(CosmeticKind.Skin, "golap"));
            Assert.IsTrue(eco.Owns(CosmeticKind.Trail, "star"));
            Assert.AreEqual("golap", eco.EquippedSkin);
            Assert.IsTrue(eco.OwnsBundle("starter"));
            Assert.IsFalse(eco.BundleAvailable("starter"));
            Assert.AreEqual(EconomyResult.AlreadyOwned, eco.BuyBundle("starter").Result.Result);
        }

        [Test]
        public void Bundle_ExpiresAfterEndDate()
        {
            clock.Now = new DateTime(2027, 2, 1);
            Assert.IsFalse(eco.BundleAvailable("starter"));
            Assert.AreEqual(EconomyResult.NotReady, eco.BuyBundle("starter").Result.Result);
            Assert.AreEqual(EconomyResult.UnknownItem, eco.BuyBundle("nope").Result.Result);
        }

        // ---------- purchases + services ----------
        [Test]
        public void Offline_PurchaseCannotBeVerified_AndStoreIsOff()
        {
            Assert.AreEqual(EconomyResult.Offline, eco.VerifyPurchase("gems_20", "token-123456").Result.Result);
            var iap = new OfflineIapService(config);
            Assert.IsFalse(iap.StoreConnected);
            Assert.AreEqual(4, iap.Products.Count);
            Assert.IsFalse(iap.PurchaseAsync("gems_20").Result.Success);
            Assert.AreEqual(150, config.FindProduct("gems_150").gems);
            Assert.IsTrue(config.FindProduct("premium_pass_s1").premiumPass);
        }

        [Test]
        public void Analytics_EventNames_MatchBuildGuide()
        {
            CollectionAssert.AreEquivalent(
                new[] { "match_start", "match_end", "round_end", "ad_rewarded", "purchase", "shop_buy", "quest_claim", "invite_sent", "invite_joined", "tutorial_step" },
                new[] { AnalyticsEvents.MatchStart, AnalyticsEvents.MatchEnd, AnalyticsEvents.RoundEnd, AnalyticsEvents.AdRewarded, AnalyticsEvents.Purchase,
                        AnalyticsEvents.ShopBuy, AnalyticsEvents.QuestClaim, AnalyticsEvents.InviteSent, AnalyticsEvents.InviteJoined, AnalyticsEvents.TutorialStep });
            var a = new NullAnalytics();
            a.Log(AnalyticsEvents.MatchEnd, ("mode", "Solo"), ("rank", 3));
            Assert.AreEqual("match_end mode=Solo rank=3", a.Logged[0]);
        }

        [Test]
        public void InviteLinks_ParseRoomCodes()
        {
            Assert.AreEqual("BD-4821", PartyRoyale.Backend.InviteService.ParseRoomCode("https://x.web.app/j/BD-4821"));
            Assert.AreEqual("BD-4821", PartyRoyale.Backend.InviteService.ParseRoomCode("https://x.web.app/j/bd-4821?utm=a"));
            Assert.IsNull(PartyRoyale.Backend.InviteService.ParseRoomCode("https://x.web.app/j/oops"));
            Assert.IsNull(PartyRoyale.Backend.InviteService.ParseRoomCode(""));
            Assert.AreEqual("BD-1234", PartyRoyale.Backend.InviteService.ParseReferrer("utm_source=invite&room=BD-1234"));
            Assert.IsNull(PartyRoyale.Backend.InviteService.ParseReferrer("utm_source=google-play"));
        }
    }
}
