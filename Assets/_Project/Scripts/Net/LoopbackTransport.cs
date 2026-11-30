using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace PartyRoyale.Net
{
    /// <summary>
    /// In-memory network for tests and offline play: one <see cref="LoopbackHub"/>, many transports.
    /// Messages are queued and delivered on Pump(), optionally dropping unreliable ones to mimic packet loss.
    /// </summary>
    public sealed class LoopbackHub
    {
        internal readonly Dictionary<string, LoopbackTransport> Hosts = new Dictionary<string, LoopbackTransport>();
        internal readonly Dictionary<string, Dictionary<string, int>> Props = new Dictionary<string, Dictionary<string, int>>();
        /// <summary>0..1 chance an unreliable message is dropped.</summary>
        public double DropUnreliable;
        internal readonly Random Rng = new Random(7);
        public LoopbackTransport Create() => new LoopbackTransport(this);
    }

    public sealed class LoopbackTransport : INetTransport
    {
        readonly LoopbackHub hub;
        readonly Dictionary<int, LoopbackTransport> clients = new Dictionary<int, LoopbackTransport>();
        readonly Queue<(int from, byte[] data)> inbox = new Queue<(int, byte[])>();
        LoopbackTransport host;
        int nextPeer = 1;
        int maxPlayers = 8;
        bool visible;

        public LoopbackTransport(LoopbackHub hub) { this.hub = hub; }

        public bool IsHost { get; private set; }
        public bool Connected { get; private set; }
        public int LocalPeer { get; private set; } = -1;
        public string SessionName { get; private set; }
        public IReadOnlyCollection<int> Peers => clients.Keys;

        public event Action<int> PeerJoined;
        public event Action<int> PeerLeft;
        public event Action HostLost;
        public event Action<int, byte[]> Received;

        public Task<bool> HostAsync(string sessionName, bool visible, int max, IDictionary<string, int> properties)
        {
            if (hub.Hosts.ContainsKey(sessionName)) return Task.FromResult(false);
            IsHost = true; Connected = true; LocalPeer = Peer.Host; SessionName = sessionName;
            this.visible = visible; maxPlayers = max;
            hub.Hosts[sessionName] = this;
            hub.Props[sessionName] = properties != null ? new Dictionary<string, int>(properties) : new Dictionary<string, int>();
            return Task.FromResult(true);
        }

        public Task<JoinResult> JoinAsync(string sessionName) => Task.FromResult(JoinHost(sessionName));

        public Task<JoinResult> JoinRandomAsync(IDictionary<string, int> properties)
        {
            foreach (var kv in hub.Hosts)
            {
                var h = kv.Value;
                if (!h.visible || h.clients.Count + 1 >= h.maxPlayers) continue;
                var p = hub.Props[kv.Key];
                if (properties != null && properties.Any(x => !p.TryGetValue(x.Key, out var v) || v != x.Value)) continue;
                return Task.FromResult(JoinHost(kv.Key));
            }
            return Task.FromResult(JoinResult.NotFound);
        }

        JoinResult JoinHost(string name)
        {
            if (!hub.Hosts.TryGetValue(name, out var h)) return JoinResult.NotFound;
            if (h.clients.Count + 1 >= h.maxPlayers) return JoinResult.Full;
            host = h; Connected = true; SessionName = name; LocalPeer = h.nextPeer++;
            h.clients[LocalPeer] = this;
            h.PeerJoined?.Invoke(LocalPeer);
            return JoinResult.Joined;
        }

        public void Send(int peer, byte[] data, bool reliable)
        {
            if (!Connected || Drop(reliable)) return;
            if (IsHost) { if (clients.TryGetValue(peer, out var c)) c.inbox.Enqueue((Peer.Host, data)); }
            else host?.inbox.Enqueue((LocalPeer, data));
        }

        public void Broadcast(byte[] data, bool reliable)
        {
            if (!IsHost) return;
            foreach (var c in clients.Values) if (!Drop(reliable)) c.inbox.Enqueue((Peer.Host, data));
        }

        bool Drop(bool reliable) => !reliable && hub.DropUnreliable > 0 && hub.Rng.NextDouble() < hub.DropUnreliable;

        public void Pump()
        {
            while (inbox.Count > 0)
            {
                var (from, data) = inbox.Dequeue();
                Received?.Invoke(from, data);
            }
        }

        /// <summary>Simulates a client crash/timeout without a goodbye.</summary>
        public void Drop() => Leave();

        public Task ShutdownAsync() { Leave(); return Task.CompletedTask; }

        void Leave()
        {
            if (!Connected) return;
            Connected = false;
            if (IsHost)
            {
                hub.Hosts.Remove(SessionName);
                foreach (var c in clients.Values.ToList()) { c.Connected = false; c.HostLost?.Invoke(); }
                clients.Clear();
            }
            else if (host != null)
            {
                host.clients.Remove(LocalPeer);
                host.PeerLeft?.Invoke(LocalPeer);
            }
        }
    }
}
