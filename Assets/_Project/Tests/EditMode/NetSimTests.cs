using NUnit.Framework;
using PartyRoyale.Core;
using UnityEngine;

namespace PartyRoyale.Tests
{
    /// <summary>State sync contract: a client sim built with the same seed and fed the host's exported state matches the host.</summary>
    public class NetSimTests
    {
        static readonly int[] Teams = { 0, 1, 2, 3, 4, 5, 6, 7 };
        static bool[] TwoHumans => new[] { false, false, true, true, true, true, true, true };

        static void AssertSame(INetSim host, INetSim client)
        {
            var a = new float[host.StateSize];
            var b = new float[client.StateSize];
            host.ExportState(a);
            client.ExportState(b);
            CollectionAssert.AreEqual(a, b);
            CollectionAssert.AreEqual(host.Standings(), client.Standings());
        }

        static void Mirror(INetSim host, INetSim client, int ticks, SeatInput p0, SeatInput p1)
        {
            var buf = new float[host.StateSize];
            for (int t = 0; t < ticks; t++)
            {
                host.ApplyInput(0, p0, 5);
                host.ApplyInput(1, p1, 5);
                host.Step();
                host.ExportState(buf);
                client.ImportState(buf);
            }
        }

        [Test]
        public void Arena_ClientMatchesHost_AndSeesEliminations()
        {
            var cfg = ScriptableObject.CreateInstance<ArenaConfig>();
            var host = new ArenaSim(cfg, Teams, TwoHumans, 5);
            var client = new ArenaSim(cfg, Teams, TwoHumans, 5);
            var push = new SeatInput { TargetX = 0f, TargetY = 0f, HasTarget = true, Boost = true };
            var stay = new SeatInput { TargetX = 170f, TargetY = 235f, HasTarget = true };
            int eliminationsSeen = 0;
            var buf = new float[host.StateSize];
            for (int t = 0; t < 60 * 20 && !host.IsDone; t++)
            {
                host.ApplyInput(0, push, 5);
                host.ApplyInput(1, stay, 5);
                host.Step();
                host.ExportState(buf);
                client.ImportState(buf);
                for (int e = 0; e < client.EventCount; e++)
                    if (client.Events[e].Type == ArenaEventType.Eliminated) eliminationsSeen++;
            }
            AssertSame(host, client);
            Assert.AreEqual(8 - host.AliveCount, eliminationsSeen);
            Assert.IsFalse(host.Bodies[0].Alive, "seat 0 steered off the platform");
            Object.DestroyImmediate(cfg);
        }

        [Test]
        public void Race_ClientMatchesHost()
        {
            var cfg = ScriptableObject.CreateInstance<RaceConfig>();
            var host = new RaceSim(cfg, TwoHumans, 9);
            var client = new RaceSim(cfg, TwoHumans, 9);
            Mirror(host, client, 60 * 10,
                new SeatInput { TargetX = 50f, HasTarget = true, Boost = true },
                new SeatInput { TargetX = 300f, HasTarget = true });
            AssertSame(host, client);
            Assert.AreEqual(50f / 340f, host.Runners[0].Lane, 1e-4f);
            Assert.AreEqual(300f / 340f, host.Runners[1].Lane, 1e-4f);
            Assert.AreEqual(host.Obstacles.Length, client.Obstacles.Length, "same seed, same course");
            Object.DestroyImmediate(cfg);
        }

        [Test]
        public void Bazar_ClientMatchesHost_AndSeesPickups()
        {
            var cfg = ScriptableObject.CreateInstance<BazarConfig>();
            var host = new BazarSim(cfg, TwoHumans, 3);
            var client = new BazarSim(cfg, TwoHumans, 3);
            int pickups = 0;
            var buf = new float[host.StateSize];
            for (int t = 0; t < 60 * 15; t++)
            {
                host.Step();
                host.ExportState(buf);
                client.ImportState(buf);
                pickups += client.PickupCount;
            }
            AssertSame(host, client);
            int collected = 0;
            for (int i = 0; i < 8; i++) collected += host.Players[i].Collected;
            Assert.Greater(collected, 0);
            Assert.Greater(pickups, 0, "client derives pickup effects from state changes");
            Object.DestroyImmediate(cfg);
        }

        [Test]
        public void BotTakeover_SeatStartsPlayingByItself()
        {
            var cfg = ScriptableObject.CreateInstance<BazarConfig>();
            var sim = new BazarSim(cfg, new bool[8], 1); // all human, nobody moves on their own
            for (int i = 0; i < 8; i++) sim.ApplyInput(i, new SeatInput { TargetX = sim.Players[i].X, TargetY = sim.Players[i].Y, HasTarget = true }, 5);
            for (int t = 0; t < 120; t++) sim.Step();
            float x0 = sim.Players[2].X, y0 = sim.Players[2].Y;
            sim.SetBot(2, true);
            for (int t = 0; t < 120; t++) sim.Step();
            Assert.IsTrue(sim.IsBot(2));
            Assert.Greater(Vector2.Distance(new Vector2(x0, y0), new Vector2(sim.Players[2].X, sim.Players[2].Y)), 5f);
            Object.DestroyImmediate(cfg);
        }
    }
}
