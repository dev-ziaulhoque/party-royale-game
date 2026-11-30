using NUnit.Framework;
using PartyRoyale.Core;
using UnityEngine;

namespace PartyRoyale.Tests
{
    public class RaceSimTests
    {
        RaceConfig cfg;

        [SetUp] public void SetUp() => cfg = ScriptableObject.CreateInstance<RaceConfig>();
        [TearDown] public void TearDown() => Object.DestroyImmediate(cfg);

        static bool[] OneHuman => new[] { false, true, true, true, true, true, true, true };
        static bool[] AllHuman => new bool[8];
        static void Steps(RaceSim s, int n) { for (int i = 0; i < n; i++) s.Step(); }

        /// <summary>Puts every human in a lane with no obstacles (far left edge of the road is still clamped to 0.1).</summary>
        static RaceSim ClearRoadSim(RaceConfig c, bool[] bots, int seed = 1)
        {
            c.obstacleStart = 10000f; // no obstacles on the course
            return new RaceSim(c, bots, seed);
        }

        [Test]
        public void Defaults_MatchPrototype()
        {
            Assert.AreEqual(118f, cfg.goal);
            Assert.AreEqual(24f, cfg.maxTime);
            Assert.AreEqual(5f, cfg.playerBaseSpeed);
            Assert.AreEqual(1.7f, cfg.boostMultiplier);
            Assert.AreEqual(1.6f, cfg.playerBoostDuration);
            Assert.AreEqual(3.5f, cfg.boostCooldown);
            Assert.AreEqual(0.45f, cfg.slowMultiplier);
        }

        [Test]
        public void Obstacles_SpacedAndInLanes()
        {
            var s = new RaceSim(cfg, OneHuman, 3);
            Assert.Greater(s.Obstacles.Length, 8);
            Assert.AreEqual(16f, s.Obstacles[0].Distance, 1e-4f);
            for (int i = 0; i < s.Obstacles.Length; i++)
            {
                var o = s.Obstacles[i];
                Assert.That(o.Lane, Is.InRange(0.12f, 0.88f));
                Assert.Less(o.Distance, 128f);
                if (i > 0) Assert.That(o.Distance - s.Obstacles[i - 1].Distance, Is.InRange(7f, 12f));
            }
        }

        [Test]
        public void Human_RunsFiveUnitsPerSecond()
        {
            var s = ClearRoadSim(cfg, AllHuman);
            Steps(s, 60);
            Assert.AreEqual(5f, s.Runners[0].Distance, 0.01f);
        }

        [Test]
        public void Boost_IsFasterForItsDuration_ThenCoolsDown()
        {
            var s = ClearRoadSim(cfg, AllHuman);
            Assert.IsTrue(s.TryBoost(0));
            Assert.IsFalse(s.TryBoost(0));
            Steps(s, 60);
            Assert.AreEqual(5f * 1.7f, s.Runners[0].Distance, 0.05f);
            Assert.AreEqual(1f - 1f / 3.5f, s.CooldownFraction(0), 0.01f);
            Steps(s, 60 * 3);
            Assert.IsTrue(s.TryBoost(0));
        }

        [Test]
        public void Pothole_SlowsForOneSecond_CowStops_EachHitOnce()
        {
            var s = new RaceSim(cfg, AllHuman, 5);
            // Steer human 0 into the first obstacle's lane and run until it is passed.
            var first = s.Obstacles[0];
            s.SetHumanLane(0, first.Lane);
            int guard = 0;
            while (!s.HasHit(0, 0) && guard++ < 60 * 10) s.Step();
            Assert.IsTrue(s.HasHit(0, 0));
            var r = s.Runners[0];
            if (first.Type == RaceObstacleType.Cow) Assert.Greater(r.Stop, 0.9f);
            else Assert.Greater(r.Slow, 0.9f);

            float d0 = s.Runners[0].Distance;
            s.Step();
            float step = s.Runners[0].Distance - d0;
            float expected = first.Type == RaceObstacleType.Cow ? 0f : 5f * 0.45f / 60f;
            Assert.AreEqual(expected, step, 1e-4f);

            // A human in another lane is not affected by that obstacle.
            Assert.IsFalse(s.HasHit(0, 1) && Mathf.Abs(s.Runners[1].Lane - first.Lane) >= cfg.hitLaneWidth);
        }

        [Test]
        public void Lane_IsClampedToRoad()
        {
            var s = new RaceSim(cfg, AllHuman, 1);
            s.SetHumanLane(0, -1f);
            Assert.AreEqual(0.1f, s.Runners[0].Lane);
            s.SetHumanLane(0, 2f);
            Assert.AreEqual(0.9f, s.Runners[0].Lane);
        }

        [Test]
        public void Standings_FarthestFirst_TiesKeepSeatOrder()
        {
            var s = new RaceSim(cfg, AllHuman, 1);
            float[] d = { 10f, 50f, 30f, 50f, 0f, 5f, 30f, 1f };
            for (int i = 0; i < 8; i++) s.Runners[i].Distance = d[i];
            CollectionAssert.AreEqual(new[] { 1, 3, 2, 6, 0, 5, 7, 4 }, s.Standings());
            Assert.AreEqual(5, s.PositionOf(0));
            Assert.AreEqual(1, s.PositionOf(1));
            Assert.AreEqual(2, s.PositionOf(3));
        }

        [Test]
        public void Done_AtGoalOrTimeUp()
        {
            var s = new RaceSim(cfg, OneHuman, 1);
            Assert.IsFalse(s.IsDone);
            s.Runners[4].Distance = 118f;
            Assert.IsTrue(s.IsDone);

            var t = ClearRoadSim(cfg, AllHuman);
            for (int i = 0; i < 8; i++) t.Runners[i].BaseSpeed = 0.1f;
            int guard = 0;
            while (!t.IsDone && guard++ < 60 * 30) t.Step();
            Assert.AreEqual(24f, t.Time, 2f / 60f);
        }

        [Test]
        public void Bots_HaveRandomMishapsAndBoosts_AndFinish()
        {
            var s = new RaceSim(cfg, OneHuman, 11);
            bool sawStopOrSlow = false, sawBoost = false;
            int guard = 0;
            while (!s.IsDone && guard++ < 60 * 30)
            {
                s.Step();
                for (int i = 1; i < 8; i++)
                {
                    if (s.Runners[i].Slow > 0f || s.Runners[i].Stop > 0f) sawStopOrSlow = true;
                    if (s.Runners[i].Boost > 0f) sawBoost = true;
                }
            }
            Assert.IsTrue(sawStopOrSlow);
            Assert.IsTrue(sawBoost);
            for (int i = 1; i < 8; i++) Assert.That(s.Runners[i].BaseSpeed, Is.InRange(4.4f, 5.25f));
            CollectionAssert.AreEquivalent(new[] { 0, 1, 2, 3, 4, 5, 6, 7 }, s.Standings());
        }
    }
}
