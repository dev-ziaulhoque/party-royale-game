using System;
using NUnit.Framework;
using PartyRoyale.Core;
using UnityEngine;

namespace PartyRoyale.Tests
{
    public class PlayerServicesTests
    {
        sealed class FakeClock : IClock { public DateTime Now { get; set; } = new DateTime(2026, 11, 30, 9, 0, 0); }

        EconomyConfig config;
        InMemorySaveStore store;
        FakeClock clock;
        LocalEconomyService svc;

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<EconomyConfig>();
            store = new InMemorySaveStore();
            clock = new FakeClock();
            svc = new LocalEconomyService(config, store, clock);
        }

        [TearDown] public void TearDown() => UnityEngine.Object.DestroyImmediate(config);

        [Test]
        public void SeasonClock_CountsCalendarDays()
        {
            var now = new DateTime(2026, 11, 30, 23, 0, 0);
            Assert.AreEqual(24, SeasonClock.DaysLeft(now, "2026-12-24"));
            Assert.AreEqual(0, SeasonClock.DaysLeft(now, "2026-11-30"));
            Assert.AreEqual(0, SeasonClock.DaysLeft(now, "2026-11-01"));
            Assert.AreEqual(0, SeasonClock.DaysLeft(now, "not a date"));
            Assert.AreEqual(24, svc.SeasonDaysLeft);
        }

        [Test]
        public void FriendCode_GeneratedOnce_AndKept()
        {
            string code = svc.MyFriendCode;
            Assert.IsTrue(FriendCode.IsValid(code));
            var again = new LocalEconomyService(config, store, clock);
            Assert.AreEqual(code, again.MyFriendCode);
        }

        [Test]
        public void AddFriend_ValidatesAndStores()
        {
            int changed = 0;
            svc.FriendsChanged += () => changed++;
            Assert.AreEqual(FriendAddResult.InvalidCode, svc.AddFriend("abc"));
            Assert.AreEqual(FriendAddResult.IsYou, svc.AddFriend(svc.MyFriendCode.ToLowerInvariant()));
            Assert.AreEqual(FriendAddResult.Added, svc.AddFriend(" ab12cd "));
            Assert.AreEqual(FriendAddResult.AlreadyAdded, svc.AddFriend("AB12CD"));
            Assert.AreEqual(1, changed);
            var again = new LocalEconomyService(config, store, clock);
            Assert.AreEqual(1, again.Friends.Count);
            Assert.AreEqual("AB12CD", again.Friends[0].Code);
            Assert.IsTrue(again.Friends[0].Pending);
        }

        [Test]
        public void SaveSettings_RaisesEvent_AndPersists()
        {
            int changed = 0;
            svc.SettingsChanged += () => changed++;
            svc.Settings.quality = QualityTier.Low;
            svc.Settings.showFps = true;
            svc.SaveSettings();
            Assert.AreEqual(1, changed);
            var again = new LocalEconomyService(config, store, clock);
            Assert.AreEqual(QualityTier.Low, again.Settings.quality);
            Assert.IsTrue(again.Settings.showFps);
        }

        [Test]
        public void OldSaveWithoutNewFields_IsRepaired()
        {
            store.Json = "{\"version\":1,\"profile\":{\"coins\":999,\"gems\":1,\"xp\":0,\"skin\":\"nila\",\"trail\":\"none\"}}";
            var s = new LocalEconomyService(config, store, clock);
            Assert.AreEqual(999, s.Coins);
            Assert.IsTrue(FriendCode.IsValid(s.MyFriendCode));
            Assert.AreEqual(0, s.Friends.Count);
            Assert.IsTrue(s.Owns(CosmeticKind.Skin, "nila"));
        }
    }
}
