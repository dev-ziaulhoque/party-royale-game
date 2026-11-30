using System;

namespace PartyRoyale.Core
{
    /// <summary>One seat in a match. Bots must be shown as bots in the UI (Build Guide section 8).</summary>
    public sealed class PlayerInfo
    {
        public int Index { get; }
        public string Name { get; }
        public bool IsLocal { get; }
        public bool IsBot { get; }
        public int Team { get; }
        public string ColorHex { get; }

        public PlayerInfo(int index, string name, bool isLocal, bool isBot, int team, string colorHex)
        {
            Index = index; Name = name; IsLocal = isLocal; IsBot = isBot; Team = team; ColorHex = colorHex;
        }

        /// <summary>
        /// Offline roster like the prototype: seat 0 is the local player, the rest are bots;
        /// team = index / teamSize.
        /// </summary>
        public static PlayerInfo[] CreateOfflineRoster(MatchConfig config, int teamSize, string localColorHex)
        {
            int n = config.playersPerMatch;
            if (teamSize < 1 || n % teamSize != 0) throw new ArgumentException("teamSize must divide player count");
            if (config.botNames.Length < n - 1 || config.botColors.Length < n - 1)
                throw new ArgumentException("MatchConfig needs a bot name and colour for every bot seat");

            var roster = new PlayerInfo[n];
            roster[0] = new PlayerInfo(0, config.localPlayerName, true, false, 0, localColorHex);
            for (int i = 1; i < n; i++)
                roster[i] = new PlayerInfo(i, config.botNames[i - 1], false, true, i / teamSize, config.botColors[i - 1]);
            return roster;
        }
    }
}
