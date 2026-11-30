using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace PartyRoyale.Net
{
    /// <summary>Peer id of the host in every transport.</summary>
    public static class Peer { public const int Host = 0; }

    public enum JoinResult { Joined, NotFound, Full, Failed }

    /// <summary>
    /// What the game needs from a networking library (Photon Fusion in the real game, an in-memory loopback in
    /// tests). Host mode: one peer hosts the session and relays everything; clients talk to the host only.
    /// Peer 0 is always the host; clients get 1, 2, 3...
    /// </summary>
    public interface INetTransport
    {
        bool IsHost { get; }
        bool Connected { get; }
        int LocalPeer { get; }
        string SessionName { get; }
        IReadOnlyCollection<int> Peers { get; }

        /// <summary>Host side: a client connected / left (including timeouts).</summary>
        event Action<int> PeerJoined;
        event Action<int> PeerLeft;
        /// <summary>Client side: the host is gone (host quit or connection lost).</summary>
        event Action HostLost;
        event Action<int, byte[]> Received;

        /// <summary>Creates a session. Private rooms are not listed; public ones carry matchmaking properties.</summary>
        Task<bool> HostAsync(string sessionName, bool visible, int maxPlayers, IDictionary<string, int> properties);
        /// <summary>Joins by session name (room code).</summary>
        Task<JoinResult> JoinAsync(string sessionName);
        /// <summary>Joins any open public session that matches the properties, or <see cref="JoinResult.NotFound"/>.</summary>
        Task<JoinResult> JoinRandomAsync(IDictionary<string, int> properties);

        /// <summary>Client → host, or host → one client.</summary>
        void Send(int peer, byte[] data, bool reliable);
        /// <summary>Host → all clients.</summary>
        void Broadcast(byte[] data, bool reliable);
        /// <summary>Called every frame by the owner (loopback delivers messages here).</summary>
        void Pump();
        Task ShutdownAsync();
    }
}
