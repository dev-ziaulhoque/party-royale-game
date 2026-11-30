using NUnit.Framework;
using PartyRoyale.Core;
using UnityEngine;

namespace PartyRoyale.Tests
{
    public class BazarSimTests
    {
        BazarConfig cfg;

        [SetUp] public void SetUp() => cfg = ScriptableObject.CreateInstance<BazarConfig>();
        [TearDown] public void TearDown() => Object.DestroyImmediate(cfg);

        static bool[] OneHuman => new[] { false, true, true, true, true, true, true, true };
        static bool[] AllHuman => new bool[8];
        static void Steps(BazarSim s, int n) { for (int i = 0; i < n; i++) s.Step(); }

        static void HoldStill(BazarSim s)
        {
            for (int i = 0; i < s.PlayerCount; i++)
                if (!s.IsBot(i)) s.SetHumanInput(i, s.Players[i].X, s.Players[i].Y, 0.2f);
        }

        static void ClearItems(BazarSim s)
        {
            for (int k = 0; k < s.Items.Length; k++) s.Items[k].Active = false;
        }

        [Test]
        public void Defaults_MatchPrototype()
        {
            Assert.AreEqual(28f, cfg.maxTime);
            Assert.AreEqual(13, cfg.itemsOnField);
            Assert.AreEqual(9f, cfg.itemLife);
            Assert.AreEqual(3, cfg.fishValue);
            Assert.AreEqual(1, cfg.mangoValue);
            Assert.AreEqual(-2, cfg.rottenValue);
            Assert.AreEqual(1.8f, cfg.boostDuration);
            Assert.AreEqual(3.5f, cfg.boostCooldown);
        }

        [Test]
        public void Field_KeepsThirteenItems_InsideMargins()
        {
            cfg.pickupRadius = 0f; // nobody picks anything up in this test
            var s = new BazarSim(cfg, AllHuman, 2);
            HoldStill(s);
            s.Step();
            Assert.AreEqual(13, s.ActiveItemCount);
            for (int k = 0; k < s.Items.Length; k++)
            {
                if (!s.Items[k].Active) continue;
                Assert.That(s.Items[k].X, Is.InRange(30f, 310f));
                Assert.That(s.Items[k].Y, Is.InRange(40f, 430f));
            }
        }

        [Test]
        public void Items_ExpireAfterNineSeconds_AndAreReplaced()
        {
            cfg.pickupRadius = 0f;
            var s = new BazarSim(cfg, AllHuman, 2);
            HoldStill(s);
            s.Step();
            int firstSlot = -1, firstSerial = 0;
            for (int k = 0; k < s.Items.Length; k++)
                if (s.Items[k].Active) { firstSlot = k; firstSerial = s.Items[k].Serial; break; }
            Steps(s, 9 * 60 + 2);
            Assert.IsFalse(s.Items[firstSlot].Active && s.Items[firstSlot].Serial == firstSerial, "original item expired");
            s.Step();
            Assert.AreEqual(13, s.ActiveItemCount);
        }

        [Test]
        public void Pickup_AddsValue_RottenCostsTwo_ScoreNeverNegative()
        {
            cfg.itemsOnField = 0; // only the items placed by the test
            var s = new BazarSim(cfg, AllHuman, 2);
            HoldStill(s);
            s.Step();
            ClearItems(s);
            ref var p = ref s.Players[0];

            s.PlaceItem(0, p.X, p.Y, BazarItemType.Rotten);
            s.Step();
            Assert.AreEqual(0, s.Players[0].Score, "score floors at 0");
            Assert.AreEqual(0, s.Players[0].Collected);

            ClearItems(s);
            s.PlaceItem(0, s.Players[0].X, s.Players[0].Y, BazarItemType.Fish);
            s.PlaceItem(1, s.Players[0].X + 5f, s.Players[0].Y, BazarItemType.Mango);
            s.Step();
            Assert.AreEqual(4, s.Players[0].Score);
            Assert.AreEqual(2, s.Players[0].Collected);

            ClearItems(s);
            s.PlaceItem(0, s.Players[0].X, s.Players[0].Y, BazarItemType.Rotten);
            s.Step();
            Assert.AreEqual(2, s.Players[0].Score);
            Assert.AreEqual(2, s.Players[0].Collected, "rotten items do not count as collected");
            Assert.GreaterOrEqual(s.PickupCount, 1);
        }

        [Test]
        public void Standings_ScoreThenCollectedThenSeat()
        {
            var s = new BazarSim(cfg, AllHuman, 1);
            int[] score = { 5, 9, 5, 0, 9, 5, 1, 0 };
            int[] coll = { 3, 4, 4, 0, 5, 3, 1, 0 };
            for (int i = 0; i < 8; i++) { s.Players[i].Score = score[i]; s.Players[i].Collected = coll[i]; }
            CollectionAssert.AreEqual(new[] { 4, 1, 2, 0, 5, 6, 3, 7 }, s.Standings());
        }

        [Test]
        public void Bot_TargetsBestGoodItem_IgnoresRotten()
        {
            cfg.itemsOnField = 0;
            var s = new BazarSim(cfg, OneHuman, 4);
            s.Step();
            ClearItems(s);
            var bot = s.Players[1];
            s.PlaceItem(0, bot.X + 20f, bot.Y, BazarItemType.Rotten);       // closest but rotten
            s.PlaceItem(1, bot.X + 50f, bot.Y, BazarItemType.Mango);        // 50 - 10 = 40
            s.PlaceItem(2, bot.X + 60f, bot.Y, BazarItemType.Fish);         // 60 - 30 = 30 → best
            s.Players[1].Retarget = 0f;
            BotBrain.BazarTarget(s, 1, 1f / 60f, out float tx, out float ty);
            Assert.AreEqual(s.Items[2].X, tx);
            Assert.AreEqual(s.Items[2].Y, ty);
        }

        [Test]
        public void Speed_IsCapped_AndPlayersStayOnField()
        {
            var s = new BazarSim(cfg, AllHuman, 1);
            for (int i = 0; i < 8; i++) s.SetHumanInput(i, -1000f, -1000f, 5f);
            Steps(s, 120);
            for (int i = 0; i < 8; i++)
            {
                var p = s.Players[i];
                Assert.LessOrEqual(Mathf.Sqrt(p.Vx * p.Vx + p.Vy * p.Vy), 3.6f + 1e-3f);
                Assert.GreaterOrEqual(p.X, 12f);
                Assert.GreaterOrEqual(p.Y, 12f);
            }
            Assert.IsTrue(s.TryBoost(0));
            Steps(s, 10);
            var b = s.Players[0];
            Assert.LessOrEqual(Mathf.Sqrt(b.Vx * b.Vx + b.Vy * b.Vy), 6.5f + 1e-3f);
        }

        [Test]
        public void Round_EndsAt28Seconds_Deterministic()
        {
            int[] Run(int seed)
            {
                var s = new BazarSim(cfg, OneHuman, seed);
                int guard = 0;
                while (!s.IsDone && guard++ < 60 * 40) s.Step();
                Assert.AreEqual(28f, s.Time, 2f / 60f);
                int total = 0;
                for (int i = 1; i < 8; i++) total += s.Players[i].Collected;
                Assert.Greater(total, 0, "bots collect items");
                return s.Standings();
            }
            CollectionAssert.AreEqual(Run(9), Run(9));
        }
    }
}
