using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using PartyRoyale.Core;

namespace PartyRoyale.Net
{
    public enum RoomRole { Failed, Host, Client }

    /// <summary>Create/join rooms and quick match on any transport (Build Guide section 8).</summary>
    public static class RoomService
    {
        public const float QuickMatchSeconds = 10f;
        public const string ModeProperty = "mode";

        /// <summary>Private room: not listed, session name = room code, up to 8 players.</summary>
        public static async Task<RoomRole> CreatePrivateAsync(INetTransport t, string roomCode) =>
            await t.HostAsync(roomCode, false, GameInfo.PlayersPerMatch, null) ? RoomRole.Host : RoomRole.Failed;

        public static async Task<JoinResult> JoinByCodeAsync(INetTransport t, string input)
        {
            string code = RoomCode.Normalize(input);
            if (!RoomCode.IsValid(code)) return JoinResult.NotFound;
            return await t.JoinAsync(code);
        }

        /// <summary>
        /// Quick match (Solo): join a public room of the same mode if one is open; otherwise after
        /// <paramref name="timeoutSeconds"/> host a public room yourself (bots fill the empty seats when it starts).
        /// <paramref name="delay"/> lets tests run without waiting.
        /// </summary>
        public static async Task<RoomRole> QuickMatchAsync(INetTransport t, GameMode mode, string newRoomCode,
            float timeoutSeconds = QuickMatchSeconds, Func<int, Task> delay = null)
        {
            var props = new Dictionary<string, int> { { ModeProperty, (int)mode } };
            delay ??= ms => Task.Delay(ms);
            const int step = 1000;
            for (int waited = 0; waited < timeoutSeconds * 1000; waited += step)
            {
                var r = await t.JoinRandomAsync(props);
                if (r == JoinResult.Joined) return RoomRole.Client;
                await delay(step);
            }
            return await t.HostAsync(newRoomCode, true, GameInfo.PlayersPerMatch, props) ? RoomRole.Host : RoomRole.Failed;
        }
    }
}
