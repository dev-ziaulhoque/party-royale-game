using System;
using System.Collections.Generic;
using PartyRoyale.Core;
using PartyRoyale.MiniGames;

namespace PartyRoyale.Net
{
    /// <summary>
    /// One networked room, host or client, on top of any <see cref="INetTransport"/> (Photon Fusion in the game,
    /// loopback in tests). The host owns the simulation: it runs the match, receives client inputs, broadcasts
    /// state snapshots and round results. Clients only send input and mirror what the host says.
    /// Disconnects: a client's seat waits <see cref="ReconnectGraceSeconds"/> then a bot takes it over.
    /// Host quit: clients continue the current round offline against bots.
    /// </summary>
    public sealed class NetSession : IMatchNet
    {
        public const float ReconnectGraceSeconds = 15f;
        public const float InputSendInterval = 1f / 30f;

        readonly INetTransport transport;
        readonly IMatchPeer match;
        readonly MatchConfig matchConfig;
        readonly string localName;
        readonly string localColor;
        readonly SeatInfo[] seats = new SeatInfo[GameInfo.PlayersPerMatch];
        readonly Dictionary<int, int> seatOfPeer = new Dictionary<int, int>();
        readonly Dictionary<int, float> grace = new Dictionary<int, float>(); // seat -> seconds left
        readonly Dictionary<int, string> graceName = new Dictionary<int, string>();
        MatchSettings settings;
        float[] stateBuf = new float[0];
        float inputTimer;
        int maxHumans = 2;

        public bool IsHost => transport.IsHost;
        public string RoomCode => transport.SessionName;
        public int LocalSeat { get; private set; } = -1;
        public bool InMatch { get; private set; }
        public IReadOnlyList<SeatInfo> Seats => seats;
        public int HumanCount { get { int n = 0; foreach (var s in seats) if (s.Peer >= 0 || (s.Seat == 0 && IsHost)) n++; return n; } }

        public event Action RosterChanged;
        /// <summary>The host started the match (clients: roster and settings are final).</summary>
        public event Action<MatchSettings> MatchStarted;
        /// <summary>This client lost the host; the round continues offline.</summary>
        public event Action HostLeft;

        public NetSession(INetTransport transport, IMatchPeer match, MatchConfig matchConfig, string localName, string localColorHex)
        {
            this.transport = transport; this.match = match; this.matchConfig = matchConfig;
            this.localName = localName; localColor = localColorHex;
            for (int i = 0; i < seats.Length; i++) seats[i] = Empty(i);
            transport.Received += OnReceived;
            transport.PeerJoined += OnPeerJoined;
            transport.PeerLeft += OnPeerLeft;
            transport.HostLost += OnHostLost;
        }

        static SeatInfo Empty(int seat) => new SeatInfo { Seat = seat, Peer = -1, Name = "", ColorHex = "", IsBot = true };

        // ---------------- host ----------------
        /// <summary>Host: seat 0 is you. <paramref name="humanSlots"/> = how many seats friends may take (2 duo, 4 squad/custom, 8 quick match).</summary>
        public void BecomeHost(int humanSlots, MatchSettings matchSettings)
        {
            maxHumans = Math.Max(1, Math.Min(seats.Length, humanSlots));
            settings = matchSettings;
            seats[0] = new SeatInfo { Seat = 0, Peer = Peer.Host, Name = localName, ColorHex = localColor, IsBot = false };
            LocalSeat = 0;
            seatOfPeer[Peer.Host] = 0;
            RosterChanged?.Invoke();
        }

        /// <summary>Host: start now. Empty seats become labelled bots.</summary>
        public void StartMatchAsHost()
        {
            if (!IsHost || InMatch) return;
            FillBots();
            var players = BuildPlayers(settings.TeamSize);
            transport.Broadcast(NetCodec.Roster(seats), true);
            transport.Broadcast(NetCodec.MatchStart(settings.Mode, settings.TeamSize, ToArray(settings.Rounds)), true);
            InMatch = true;
            match.StartMatch(settings, players, NetRole.Host, this);
            MatchStarted?.Invoke(settings);
        }

        void FillBots()
        {
            int bot = 0;
            for (int i = 0; i < seats.Length; i++)
            {
                if (seats[i].Peer >= 0 || (grace.ContainsKey(i))) continue;
                int b = bot++;
                seats[i] = new SeatInfo
                {
                    Seat = i, Peer = -1, IsBot = true,
                    Name = matchConfig.botNames[b % matchConfig.botNames.Length],
                    ColorHex = matchConfig.botColors[b % matchConfig.botColors.Length],
                };
            }
            // Seats in a reconnect grace keep their human name/colour but are bots from the first tick? No: they idle.
        }

        PlayerInfo[] BuildPlayers(int teamSize)
        {
            var list = new PlayerInfo[seats.Length];
            for (int i = 0; i < seats.Length; i++)
            {
                var s = seats[i];
                bool local = s.Peer == transport.LocalPeer && s.Peer >= 0;
                list[i] = new PlayerInfo(i, string.IsNullOrEmpty(s.Name) ? matchConfig.botNames[i % matchConfig.botNames.Length] : s.Name,
                    local, s.IsBot && s.Peer < 0 && !local, i / teamSize,
                    string.IsNullOrEmpty(s.ColorHex) ? matchConfig.botColors[i % matchConfig.botColors.Length] : s.ColorHex);
            }
            return list;
        }

        static MiniGameId[] ToArray(IReadOnlyList<MiniGameId> l) { var a = new MiniGameId[l.Count]; for (int i = 0; i < a.Length; i++) a[i] = l[i]; return a; }

        void OnPeerJoined(int peer)
        {
            // The seat is assigned when the client's Hello arrives.
        }

        void OnPeerLeft(int peer)
        {
            if (!IsHost || !seatOfPeer.TryGetValue(peer, out int seat)) return;
            seatOfPeer.Remove(peer);
            if (InMatch)
            {
                grace[seat] = ReconnectGraceSeconds;
                graceName[seat] = seats[seat].Name;
                seats[seat].Peer = -1; // idle seat, waiting for a reconnect
            }
            else seats[seat] = Empty(seat);
            transport.Broadcast(NetCodec.Roster(seats), true);
            RosterChanged?.Invoke();
        }

        void OnHello(int peer, string name, string color)
        {
            if (!IsHost || seatOfPeer.ContainsKey(peer)) return;
            int seat = -1;
            foreach (var kv in graceName) if (kv.Value == name) { seat = kv.Key; break; } // reconnect keeps the seat
            if (seat >= 0) { grace.Remove(seat); graceName.Remove(seat); }
            else
            {
                if (InMatch) return; // no late joins into a running match
                for (int i = 1; i < maxHumans; i++) if (seats[i].Peer < 0 && !grace.ContainsKey(i)) { seat = i; break; }
            }
            if (seat < 0) { transport.Send(peer, NetCodec.Simple(MsgType.Bye), true); return; }
            seats[seat] = new SeatInfo { Seat = seat, Peer = peer, Name = name, ColorHex = color, IsBot = false };
            seatOfPeer[peer] = seat;
            transport.Broadcast(NetCodec.Roster(seats), true);
            if (InMatch) // late reconnect: tell the client where the match is
            {
                transport.Send(peer, NetCodec.MatchStart(settings.Mode, settings.TeamSize, ToArray(settings.Rounds)), true);
                // The match peer sees the seat as human again.
            }
            RosterChanged?.Invoke();
        }

        // ---------------- client ----------------
        /// <summary>Client: introduce yourself to the host (call after joining).</summary>
        public void SendHello() => transport.Send(Peer.Host, NetCodec.Hello(localName, localColor), true);

        void OnHostLost()
        {
            if (IsHost) return;
            bool wasInMatch = InMatch;
            InMatch = false;
            if (wasInMatch && match.MatchRunning) match.ContinueOffline();
            HostLeft?.Invoke();
        }

        // ---------------- messages ----------------
        void OnReceived(int from, byte[] d)
        {
            switch (NetCodec.TypeOf(d))
            {
                case MsgType.Hello:
                    NetCodec.ReadHello(d, out string name, out string color);
                    OnHello(from, name, color);
                    break;
                case MsgType.Input:
                    NetCodec.ReadInput(d, out int seat, out var input);
                    if (IsHost && seatOfPeer.TryGetValue(from, out int owned) && owned == seat && InMatch) match.SetRemoteInput(seat, input);
                    break;
                case MsgType.Roster:
                    if (IsHost) break;
                    var r = NetCodec.ReadRoster(d);
                    for (int i = 0; i < r.Length && i < seats.Length; i++) seats[i] = r[i];
                    LocalSeat = -1;
                    for (int i = 0; i < seats.Length; i++) if (seats[i].Peer == transport.LocalPeer) LocalSeat = i;
                    RosterChanged?.Invoke();
                    break;
                case MsgType.MatchStart:
                    if (IsHost) break;
                    NetCodec.ReadMatchStart(d, out var mode, out int teamSize, out var rounds);
                    settings = MatchSettings.ForMode(mode);
                    if (mode == GameMode.Custom)
                    {
                        settings.SetTeamSize(teamSize);
                        foreach (var g in MatchSettings.AllMiniGames) if (Array.IndexOf(rounds, g) < 0) settings.ToggleRound(g);
                    }
                    InMatch = true;
                    match.StartMatch(settings, BuildPlayers(teamSize), NetRole.Client, null);
                    MatchStarted?.Invoke(settings);
                    break;
                case MsgType.RoundStart:
                    NetCodec.ReadRoundStart(d, out int idx, out int seed);
                    match.ClientRoundStart(idx, seed);
                    break;
                case MsgType.Go: match.ClientGo(); break;
                case MsgType.State:
                    int n = match.CurrentStateSize;
                    if (n == 0) break;
                    if (stateBuf.Length != n) stateBuf = new float[n];
                    if (NetCodec.ReadState(d, stateBuf) >= 0) match.ClientState(stateBuf);
                    break;
                case MsgType.RoundEnd:
                    NetCodec.ReadRoundEnd(d, out _, out var standings);
                    match.ClientRoundEnd(standings);
                    break;
                case MsgType.MatchEnd: match.ClientMatchEnd(); InMatch = false; break;
                case MsgType.Bye: OnHostLost(); break;
            }
        }

        // ---------------- IMatchNet (host broadcasts) ----------------
        public void RoundBegin(int roundIndex, int seed) => transport.Broadcast(NetCodec.RoundStart(roundIndex, seed), true);
        public void Go(int roundIndex) => transport.Broadcast(NetCodec.Go(roundIndex), true);
        public void State(int roundIndex, float[] state, int count) => transport.Broadcast(NetCodec.State(roundIndex, state, count), false);
        public void RoundEnd(int roundIndex, int[] standings) => transport.Broadcast(NetCodec.RoundEnd(roundIndex, standings), true);
        public void MatchEnd() { transport.Broadcast(NetCodec.Simple(MsgType.MatchEnd), true); InMatch = false; }

        // ---------------- per frame ----------------
        public void Tick(float dt)
        {
            transport.Pump();
            if (IsHost)
            {
                List<int> expired = null;
                var keys = new List<int>(grace.Keys);
                foreach (int seat in keys)
                {
                    grace[seat] -= dt;
                    if (grace[seat] <= 0f) (expired ??= new List<int>()).Add(seat);
                }
                if (expired != null)
                    foreach (int seat in expired)
                    {
                        grace.Remove(seat); graceName.Remove(seat);
                        int b = seat % matchConfig.botNames.Length;
                        seats[seat] = new SeatInfo { Seat = seat, Peer = -1, IsBot = true, Name = matchConfig.botNames[b], ColorHex = matchConfig.botColors[b] };
                        match.SetSeatBot(seat); // bot takeover
                        transport.Broadcast(NetCodec.Roster(seats), true);
                        RosterChanged?.Invoke();
                    }
            }
            else if (InMatch && LocalSeat >= 0 && transport.Connected)
            {
                inputTimer += dt;
                if (inputTimer >= InputSendInterval)
                {
                    inputTimer = 0f;
                    var input = match.SampleLocalInput();
                    transport.Send(Peer.Host, NetCodec.Input(LocalSeat, input), input.Boost);
                }
            }
        }

        /// <summary>Leaves the room. A host says goodbye first so clients continue offline at once.</summary>
        public System.Threading.Tasks.Task LeaveAsync()
        {
            if (IsHost && transport.Connected) transport.Broadcast(NetCodec.Simple(MsgType.Bye), true);
            InMatch = false;
            return transport.ShutdownAsync();
        }
    }
}
