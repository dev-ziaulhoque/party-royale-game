using NUnit.Framework;
using PartyRoyale.Core;
using UnityEngine;

namespace PartyRoyale.Tests
{
    public class ArenaSimTests
    {
        ArenaConfig cfg;

        [SetUp] public void SetUp() => cfg = ScriptableObject.CreateInstance<ArenaConfig>();
        [TearDown] public void TearDown() => Object.DestroyImmediate(cfg);

        static int[] Solo8 => new[] { 0, 1, 2, 3, 4, 5, 6, 7 };
        static bool[] OneHuman => new[] { false, true, true, true, true, true, true, true };
        static bool[] AllHuman => new bool[8];

        ArenaSim NewSim(int seed = 1, bool[] bots = null, int[] teams = null) =>
            new ArenaSim(cfg, teams ?? Solo8, bots ?? OneHuman, seed);

        static void Steps(ArenaSim s, int n) { for (int i = 0; i < n; i++) s.Step(); }

        /// <summary>Humans steer to where they stand (inside the deadzone) so they do not move on their own.</summary>
        static void HoldStill(ArenaSim s)
        {
            for (int i = 0; i < s.PlayerCount; i++)
                if (!s.IsBot(i)) s.SetHumanInput(i, s.Bodies[i].X, s.Bodies[i].Y, 0.2f);
        }

        static void KillAllExcept(ArenaSim s, params int[] keep)
        {
            for (int i = 0; i < s.PlayerCount; i++)
                if (System.Array.IndexOf(keep, i) < 0) s.Bodies[i].Alive = false;
        }

        [Test]
        public void Defaults_MatchPrototype()
        {
            Assert.AreEqual(150f, cfg.startRadius);
            Assert.AreEqual(3.2f, cfg.shrinkPerSecond);
            Assert.AreEqual(42f, cfg.minRadius);
            Assert.AreEqual(48f, cfg.maxTime);
            Assert.AreEqual(3f, cfg.dashCooldown);
            Assert.AreEqual(0.3f, cfg.dashDuration);
            Assert.AreEqual(2.6f, cfg.dashKnockbackMultiplier);
            Assert.AreEqual(7f, cfg.hazardInterval);
            Assert.AreEqual(1.3f, cfg.hazardWarning);
            Assert.AreEqual(0.34f, ArenaSim.AccelForSensitivity(cfg, 5), 1e-5f);
        }

        [Test]
        public void Spawn_EightOnRing_HumansReadyToDash()
        {
            var s = NewSim();
            for (int i = 0; i < 8; i++)
                Assert.AreEqual(84f, s.DistanceFromCenter(i), 0.05f);
            Assert.AreEqual(0f, s.Bodies[0].Cooldown);
            Assert.AreEqual(150f, s.Radius);
        }

        [Test]
        public void Platform_ShrinksAt3Point2PerSecond_ToMinimum()
        {
            var s = NewSim(bots: AllHuman);
            HoldStill(s);
            Steps(s, 61); // the 61st step computes the radius at t = 1.0 s
            Assert.AreEqual(150f - 3.2f, s.Radius, 0.01f);
            Steps(s, 60 * 40);
            Assert.AreEqual(42f, s.Radius, 0.001f);
        }

        [Test]
        public void OffTheEdge_IsEliminated_WithTimeAndEvent()
        {
            var s = NewSim(bots: AllHuman);
            HoldStill(s);
            Steps(s, 30);
            s.Bodies[3].X = s.CenterX + s.Radius + 6f;
            s.Bodies[3].Y = s.CenterY;
            s.SetHumanInput(3, s.Bodies[3].X, s.Bodies[3].Y, 0.2f);
            s.Step();
            Assert.IsFalse(s.Bodies[3].Alive);
            Assert.AreEqual(30f / 60f, s.Bodies[3].DieTime, 1e-4f);
            bool found = false;
            for (int e = 0; e < s.EventCount; e++)
                if (s.Events[e].Type == ArenaEventType.Eliminated && s.Events[e].Player == 3) found = true;
            Assert.IsTrue(found);
            Assert.AreEqual(7, s.AliveCount);
        }

        [Test]
        public void Dash_ImpulseCooldownAndDuration()
        {
            var s = NewSim(bots: AllHuman);
            ref var p = ref s.Bodies[0];
            Assert.IsTrue(s.TryDash(0, p.X + 100f, p.Y));
            Assert.AreEqual(8f, p.Vx, 1e-4f);
            Assert.AreEqual(3f, p.Cooldown);
            Assert.AreEqual(0.3f, p.DashTime);
            Assert.IsFalse(s.TryDash(0, p.X + 100f, p.Y), "cooling down");
            HoldStill(s);
            Steps(s, 181);
            Assert.LessOrEqual(s.Bodies[0].Cooldown, 0f);
            Assert.AreEqual(0f, s.CooldownFraction(0));
        }

        [Test]
        public void DashingPlayer_HitsTwoPointSixTimesHarder()
        {
            float PushOnB(bool aDashing)
            {
                var s = NewSim(bots: AllHuman);
                KillAllExcept(s, 0, 1);
                s.Bodies[0] = new ArenaBody { X = 170f, Y = 235f, Alive = true, DashTime = aDashing ? 0.3f : 0f, Cooldown = 3f };
                s.Bodies[1] = new ArenaBody { X = 190f, Y = 235f, Alive = true };
                HoldStill(s);
                s.Step();
                return s.Bodies[1].Vx;
            }
            float normal = PushOnB(false), dashed = PushOnB(true);
            Assert.AreEqual((24f - 20f) * 0.5f, normal, 1e-4f);
            Assert.AreEqual(normal * 2.6f, dashed, 1e-4f);
        }

        [Test]
        public void Rickshaw_WarnsThenDrivesAndKnocksPlayers()
        {
            var s = NewSim(seed: 7, bots: AllHuman);
            HoldStill(s);
            int guard = 0;
            while (!s.HazardActive && guard++ < 60 * 10) { HoldStill(s); s.Step(); }
            Assert.IsTrue(s.HazardActive);
            Assert.Greater(s.Time, 7f);
            Assert.AreEqual(1.3f, s.HazardWarn, 0.02f);
            float x0 = s.HazardX;
            Steps(s, 60); // still warning (1.3 s)
            Assert.AreEqual(x0, s.HazardX, "no movement during the warning");
            while (s.HazardWarn > 0f) s.Step();
            float x1 = s.HazardX;
            s.Step();
            Assert.AreEqual(300f / 60f, Mathf.Abs(s.HazardX - x1), 1e-3f);

            // Put player 2 right in front of the rickshaw.
            s.Bodies[2].X = s.HazardX;
            s.Bodies[2].Y = s.HazardY;
            s.Bodies[2].Vx = 0f;
            s.SetHumanInput(2, s.Bodies[2].X, s.Bodies[2].Y, 0f);
            s.Step();
            Assert.AreEqual(s.HazardDir * 6f * 0.9f, s.Bodies[2].Vx, 0.5f);
        }

        [Test]
        public void Standings_SurvivorsByCentreDistance_ThenLaterDeathsFirst()
        {
            var s = NewSim(bots: AllHuman);
            for (int i = 0; i < 8; i++) s.Bodies[i] = new ArenaBody { X = s.CenterX, Y = s.CenterY, Alive = false };
            s.Bodies[5] = new ArenaBody { X = s.CenterX + 10f, Y = s.CenterY, Alive = true };
            s.Bodies[2] = new ArenaBody { X = s.CenterX + 50f, Y = s.CenterY, Alive = true };
            s.Bodies[0].DieTime = 30f;
            s.Bodies[7].DieTime = 40f;
            s.Bodies[1].DieTime = 10f;
            s.Bodies[3].DieTime = 10f;
            s.Bodies[4].DieTime = 5f;
            s.Bodies[6].DieTime = 1f;
            CollectionAssert.AreEqual(new[] { 5, 2, 7, 0, 1, 3, 4, 6 }, s.Standings());
        }

        [Test]
        public void Done_WhenOneLeft_OrTimeUp()
        {
            var s = NewSim(bots: AllHuman);
            Assert.IsFalse(s.IsDone);
            KillAllExcept(s, 4);
            Assert.IsTrue(s.IsDone);

            var t = NewSim(bots: AllHuman);
            int guard = 0;
            while (!t.IsDone && guard++ < 60 * 60) { HoldStill(t); t.Step(); }
            Assert.IsTrue(t.IsDone);
            Assert.LessOrEqual(t.Time, 48f + 2f / 60f);
        }

        [Test]
        public void Bots_DoNotChaseTeammates()
        {
            var s = NewSim(bots: new[] { false, true, false, false, false, false, false, false }, teams: new[] { 0, 0, 1, 1, 2, 2, 3, 3 });
            KillAllExcept(s, 0, 1, 2);
            s.Bodies[1] = new ArenaBody { X = s.CenterX, Y = s.CenterY, Alive = true };
            s.Bodies[0] = new ArenaBody { X = s.CenterX + 20f, Y = s.CenterY, Alive = true }; // teammate, closest
            s.Bodies[2] = new ArenaBody { X = s.CenterX - 60f, Y = s.CenterY, Alive = true }; // enemy, farther
            BotBrain.ArenaTarget(s, 1, out float tx, out float ty, out _);
            Assert.AreEqual(s.Bodies[2].X, tx);
            Assert.AreEqual(s.Bodies[2].Y, ty);
        }

        [Test]
        public void Bots_NearEdge_HeadForCentre()
        {
            var s = NewSim();
            KillAllExcept(s, 0, 1);
            s.Bodies[1] = new ArenaBody { X = s.CenterX + s.Radius - 10f, Y = s.CenterY, Alive = true };
            s.Bodies[0] = new ArenaBody { X = s.CenterX + s.Radius - 30f, Y = s.CenterY, Alive = true };
            BotBrain.ArenaTarget(s, 1, out float tx, out float ty, out _);
            Assert.AreEqual(s.CenterX, tx);
            Assert.AreEqual(s.CenterY, ty);
        }

        [Test]
        public void FullRound_EndsAndIsDeterministicPerSeed()
        {
            int[] Run(int seed)
            {
                var s = NewSim(seed);
                int guard = 0;
                while (!s.IsDone && guard++ < 60 * 60) s.Step();
                Assert.IsTrue(s.IsDone);
                return s.Standings();
            }
            var a = Run(42);
            CollectionAssert.AreEquivalent(new[] { 0, 1, 2, 3, 4, 5, 6, 7 }, a);
            CollectionAssert.AreEqual(a, Run(42));
        }
    }
}
