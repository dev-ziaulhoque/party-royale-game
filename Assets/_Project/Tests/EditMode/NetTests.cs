using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using PartyRoyale.Core;
using PartyRoyale.MiniGames;
using PartyRoyale.Net;
using UnityEngine;

namespace PartyRoyale.Tests
{
    public class NetTests
    {
        // ---------- fake match peers: a host that really runs an ArenaSim, and a client that mirrors it ----------
        sealed class FakePeer : IMatchPeer
        {
            public ArenaSim Sim;
            public ArenaConfig Config;
            public NetRole Role;
            public IMatchNet Net;
            public PlayerInfo[] Players;
            public int Round = -1;
            public bool Went, Ended, MatchEnded, Offline;
            public int[] Standings;
            public float[] Pending;
            public readonly Dictionary<int, SeatInput> Remote = new Dictionary<int, SeatInput>();
            public readonly List<int> Bots = new List<int>();
            public SeatInput LocalInput = new SeatInput { HasTarget = true, TargetX = 100, TargetY = 100 };
            int tick;

            public int CurrentStateSize => Sim != null ? Sim.StateSize : 0;
            public bool MatchRunning => Players != null && !MatchEnded;

            public void StartMatch(MatchSettings s, PlayerInfo[] roster, NetRole role, IMatchNet net)
            {
                Role = role; Net = net; Players = roster;
                var teams = new int[roster.Length]; var bots = new bool[roster.Length];
                for (int i = 0; i < roster.Length; i++) { teams[i] = roster[i].Team; bots[i] = roster[i].IsBot; }
                Sim = new ArenaSim(Config, teams, bots, 77);
                if (role == NetRole.Host) { Round = 0; Net.RoundBegin(0, 77); Net.Go(0); }
            }

            /// <summary>Host: one 60 Hz tick (applies remote inputs, steps, publishes every 2nd tick).</summary>
            public void HostTick()
            {
                foreach (var kv in Remote) Sim.ApplyInput(kv.Key, kv.Value, 5);
                Sim.Step();
                if (++tick % 2 == 0)
                {
                    var buf = new float[Sim.StateSize];
                    Sim.ExportState(buf);
                    Net.State(0, buf, buf.Length);
                }
                if (Sim.IsDone && !Ended) { Ended = true; Net.RoundEnd(0, Sim.Standings()); Net.MatchEnd(); }
            }

            public void ClientRoundStart(int roundIndex, int seed) { Round = roundIndex; }
            public void ClientGo() { Went = true; }
            public void ClientState(float[] state) { Pending = (float[])state.Clone(); Sim.ImportState(Pending); }
            public void ClientRoundEnd(int[] standings) { Ended = true; Standings = standings; }
            public void ClientMatchEnd() { MatchEnded = true; }
            public void SetSeatBot(int seat) { Bots.Add(seat); Sim.SetBot(seat, true); }
            public void ContinueOffline() { Offline = true; }
            public void SetRemoteInput(int seat, SeatInput input) { Remote[seat] = input; }
            public SeatInput SampleLocalInput() => LocalInput;
        }

        MatchConfig matchCfg;
        ArenaConfig arenaCfg;

        [SetUp]
        public void SetUp()
        {
            matchCfg = ScriptableObject.CreateInstance<MatchConfig>();
            arenaCfg = ScriptableObject.CreateInstance<ArenaConfig>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(matchCfg);
            Object.DestroyImmediate(arenaCfg);
        }

        // ---------- codec ----------
        [Test]
        public void Codec_RoundTrips_AllMessages()
        {
            NetCodec.ReadHello(NetCodec.Hello("Rakib", "#2F7DE1"), out var n, out var c);
            Assert.AreEqual("Rakib", n); Assert.AreEqual("#2F7DE1", c);

            var seats = new[] { new SeatInfo { Seat = 0, Peer = 0, Name = "A", ColorHex = "#fff", IsBot = false }, new SeatInfo { Seat = 1, Peer = -1, Name = "B", ColorHex = "#000", IsBot = true } };
            var r = NetCodec.ReadRoster(NetCodec.Roster(seats));
            Assert.AreEqual(2, r.Length); Assert.AreEqual(-1, r[1].Peer); Assert.IsTrue(r[1].IsBot); Assert.AreEqual("A", r[0].Name);

            NetCodec.ReadMatchStart(NetCodec.MatchStart(GameMode.Custom, 4, new[] { MiniGameId.Race, MiniGameId.Bazar }), out var mode, out int ts, out var rounds);
            Assert.AreEqual(GameMode.Custom, mode); Assert.AreEqual(4, ts); CollectionAssert.AreEqual(new[] { MiniGameId.Race, MiniGameId.Bazar }, rounds);

            NetCodec.ReadRoundStart(NetCodec.RoundStart(2, 123456), out int idx, out int seed);
            Assert.AreEqual(2, idx); Assert.AreEqual(123456, seed);

            NetCodec.ReadInput(NetCodec.Input(5, new SeatInput { TargetX = 1.5f, TargetY = -2f, Boost = true, HasTarget = true }), out int seat, out var inp);
            Assert.AreEqual(5, seat); Assert.AreEqual(1.5f, inp.TargetX); Assert.IsTrue(inp.Boost);

            var state = new[] { 1f, 2f, 3.5f };
            var back = new float[3];
            Assert.AreEqual(1, NetCodec.ReadState(NetCodec.State(1, state, 3), back));
            CollectionAssert.AreEqual(state, back);
            Assert.AreEqual(-1, NetCodec.ReadState(NetCodec.State(1, state, 3), new float[4]), "size mismatch is rejected");

            NetCodec.ReadRoundEnd(NetCodec.RoundEnd(0, new[] { 3, 1, 2, 0 }), out _, out var st);
            CollectionAssert.AreEqual(new[] { 3, 1, 2, 0 }, st);
            Assert.AreEqual(MsgType.Go, NetCodec.TypeOf(NetCodec.Go(0)));
        }

        // ---------- rooms ----------
        [Test]
        public async Task Room_PrivateCreateJoinByCode_AndFull()
        {
            var hub = new LoopbackHub();
            var host = hub.Create(); var a = hub.Create();
            Assert.AreEqual(RoomRole.Host, await RoomService.CreatePrivateAsync(host, "BD-4821"));
            Assert.AreEqual(JoinResult.NotFound, await RoomService.JoinByCodeAsync(a, "bad"));
            Assert.AreEqual(JoinResult.NotFound, await RoomService.JoinByCodeAsync(a, "BD-0000"));
            Assert.AreEqual(JoinResult.Joined, await RoomService.JoinByCodeAsync(a, " bd-4821 "));
            Assert.AreEqual(1, a.LocalPeer);
            Assert.AreEqual(RoomRole.Failed, await RoomService.CreatePrivateAsync(hub.Create(), "BD-4821"), "code already in use");
            for (int i = 0; i < 6; i++) Assert.AreEqual(JoinResult.Joined, await hub.Create().JoinAsync("BD-4821"));
            Assert.AreEqual(JoinResult.Full, await hub.Create().JoinAsync("BD-4821"), "8 players max");
        }

        [Test]
        public async Task QuickMatch_JoinsOpenRoom_OrHostsAfterTimeout()
        {
            var hub = new LoopbackHub();
            int waits = 0;
            Task Delay(int ms) { waits++; return Task.CompletedTask; }

            var first = hub.Create();
            Assert.AreEqual(RoomRole.Host, await RoomService.QuickMatchAsync(first, GameMode.Solo, "BD-1111", 10f, Delay));
            Assert.AreEqual(10, waits, "waited the full 10 seconds before hosting");

            var second = hub.Create();
            waits = 0;
            Assert.AreEqual(RoomRole.Client, await RoomService.QuickMatchAsync(second, GameMode.Solo, "BD-2222", 10f, Delay));
            Assert.AreEqual(0, waits, "an open room is joined immediately");

            var duo = hub.Create();
            Assert.AreEqual(RoomRole.Host, await RoomService.QuickMatchAsync(duo, GameMode.Duo, "BD-3333", 2f, Delay), "different mode does not match");
        }

        // ---------- full protocol ----------
        async Task<(NetSession host, NetSession client, FakePeer hp, FakePeer cp, LoopbackTransport ht, LoopbackTransport ct)> Connect(LoopbackHub hub)
        {
            var ht = hub.Create(); var ct = hub.Create();
            var hp = new FakePeer { Config = arenaCfg }; var cp = new FakePeer { Config = arenaCfg };
            var host = new NetSession(ht, hp, matchCfg, "Host", "#2F7DE1");
            var client = new NetSession(ct, cp, matchCfg, "Friend", "#E5484D");
            await RoomService.CreatePrivateAsync(ht, "BD-4821");
            host.BecomeHost(2, MatchSettings.ForMode(GameMode.Duo));
            await RoomService.JoinByCodeAsync(ct, "BD-4821");
            client.SendHello();
            ht.Pump(); ct.Pump();
            return (host, client, hp, cp, ht, ct);
        }

        [Test]
        public async Task Session_RosterBotsAndMatchStart()
        {
            var hub = new LoopbackHub();
            var (host, client, hp, cp, ht, ct) = await Connect(hub);
            Assert.AreEqual("Friend", host.Seats[1].Name);
            Assert.AreEqual(1, client.LocalSeat);
            Assert.AreEqual(2, host.HumanCount);

            host.StartMatchAsHost();
            ct.Pump(); ct.Pump();
            Assert.AreEqual(NetRole.Host, hp.Role);
            Assert.AreEqual(NetRole.Client, cp.Role);
            Assert.AreEqual(8, hp.Players.Length);
            Assert.IsFalse(hp.Players[0].IsBot); Assert.IsTrue(hp.Players[0].IsLocal);
            Assert.IsFalse(hp.Players[1].IsBot); Assert.IsFalse(hp.Players[1].IsLocal, "the friend is not local on the host");
            for (int i = 2; i < 8; i++) Assert.IsTrue(hp.Players[i].IsBot, "empty seats are bots");
            Assert.IsTrue(cp.Players[1].IsLocal, "the friend is local on their own phone");
            Assert.IsFalse(cp.Players[0].IsLocal);
            Assert.AreEqual(2, cp.Players[2].Team == 1 ? 2 : 0, "duo: seats 2 and 3 are team 1");
            Assert.AreEqual(0, cp.Round);
            Assert.IsTrue(cp.Went);
        }

        [Test]
        public async Task Session_ClientInputMovesHostSim_AndStateMirrorsToClient()
        {
            var hub = new LoopbackHub();
            var (host, client, hp, cp, ht, ct) = await Connect(hub);
            host.StartMatchAsHost();
            ct.Pump();

            // The friend steers toward the far right; the host sim must move seat 1 that way.
            cp.LocalInput = new SeatInput { HasTarget = true, TargetX = 330f, TargetY = 235f, Boost = false };
            float startX = hp.Sim.Bodies[1].X;
            for (int t = 0; t < 120; t++)
            {
                client.Tick(1f / 60f);
                ht.Pump();
                host.Tick(1f / 60f);
                hp.HostTick();
                ct.Pump();
            }
            Assert.Greater(hp.Sim.Bodies[1].X, startX + 5f, "client input reached the host");

            // Latest mirrored state equals a snapshot from the host (state is sent every 2nd tick).
            var a = new float[hp.Sim.StateSize]; hp.Sim.ExportState(a);
            var b = new float[cp.Sim.StateSize]; cp.Sim.ExportState(b);
            CollectionAssert.AreEqual(a, b);
        }

        [Test]
        public async Task Session_RejectsInputForAnotherSeat()
        {
            var hub = new LoopbackHub();
            var (host, client, hp, cp, ht, ct) = await Connect(hub);
            host.StartMatchAsHost();
            ct.Pump();
            ct.Send(Peer.Host, NetCodec.Input(0, new SeatInput { HasTarget = true, TargetX = 1, TargetY = 1 }), true); // pretend to be seat 0
            ht.Pump();
            Assert.IsFalse(hp.Remote.ContainsKey(0), "a client cannot steer the host's seat");
        }

        [Test]
        public async Task Session_RoundEndAndMatchEnd_ReachClient()
        {
            var hub = new LoopbackHub();
            var (host, client, hp, cp, ht, ct) = await Connect(hub);
            host.StartMatchAsHost();
            int guard = 0;
            while (!hp.Ended && guard++ < 60 * 60) { host.Tick(1f / 60f); hp.HostTick(); }
            ct.Pump();
            Assert.IsTrue(cp.Ended);
            CollectionAssert.AreEqual(hp.Sim.Standings(), cp.Standings);
            Assert.IsTrue(cp.MatchEnded);
        }

        [Test]
        public async Task Session_Disconnect_BotTakesOverAfter15Seconds_ReconnectKeepsSeat()
        {
            var hub = new LoopbackHub();
            var (host, client, hp, cp, ht, ct) = await Connect(hub);
            host.StartMatchAsHost();
            ct.Drop(); // the friend's connection dies

            host.Tick(14f);
            Assert.AreEqual(0, hp.Bots.Count, "still waiting for a reconnect");
            host.Tick(1.5f);
            CollectionAssert.AreEqual(new[] { 1 }, hp.Bots);
            Assert.IsTrue(host.Seats[1].IsBot);
            Assert.IsTrue(hp.Sim.IsBot(1));

            // A second friend drops and returns within the grace period and keeps the seat.
            var hub2 = new LoopbackHub();
            var (host2, client2, hp2, cp2, ht2, ct2) = await Connect(hub2);
            host2.StartMatchAsHost();
            ct2.Drop();
            host2.Tick(5f);
            var back = hub2.Create();
            var s2 = new NetSession(back, new FakePeer { Config = arenaCfg }, matchCfg, "Friend", "#E5484D");
            await RoomService.JoinByCodeAsync(back, "BD-4821");
            s2.SendHello();
            ht2.Pump();
            Assert.AreEqual(1, host2.Seats[1].Peer >= 0 ? 1 : 0, "seat is human again");
            host2.Tick(20f);
            Assert.AreEqual(0, hp2.Bots.Count, "no bot takeover after reconnect");
        }

        [Test]
        public async Task Session_HostQuits_ClientContinuesOffline()
        {
            var hub = new LoopbackHub();
            var (host, client, hp, cp, ht, ct) = await Connect(hub);
            host.StartMatchAsHost();
            ct.Pump();
            bool hostLeft = false;
            client.HostLeft += () => hostLeft = true;
            await host.LeaveAsync();
            ct.Pump();
            Assert.IsTrue(cp.Offline, "the round restarts offline against bots");
            Assert.IsTrue(hostLeft);
        }

        [Test]
        public async Task Session_NoLateJoin_AndFullRoomGetsBye()
        {
            var hub = new LoopbackHub();
            var (host, client, hp, cp, ht, ct) = await Connect(hub);
            var third = hub.Create();
            var s3 = new NetSession(third, new FakePeer { Config = arenaCfg }, matchCfg, "Third", "#14A37F");
            await RoomService.JoinByCodeAsync(third, "BD-4821");
            s3.SendHello();
            ht.Pump();
            Assert.AreEqual(-1, s3.LocalSeat, "duo room has 2 human seats");
            third.Pump();
            Assert.AreEqual(2, host.HumanCount);
        }

        [Test]
        public async Task Loopback_DropsUnreliableOnly()
        {
            var hub = new LoopbackHub { DropUnreliable = 1.0 };
            var (host, client, hp, cp, ht, ct) = await Connect(hub);
            host.StartMatchAsHost();
            ct.Pump();
            Assert.IsTrue(cp.Went, "reliable messages always arrive");
            var before = cp.Pending;
            for (int t = 0; t < 10; t++) { hp.HostTick(); ct.Pump(); }
            Assert.AreEqual(before, cp.Pending, "state snapshots are unreliable and were all dropped");
        }
    }
}
