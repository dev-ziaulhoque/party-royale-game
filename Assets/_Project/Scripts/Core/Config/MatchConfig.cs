using UnityEngine;

namespace PartyRoyale.Core
{
    /// <summary>Match content: bot names/colours, team colours, room code prefix (prototype NAMES, BCOL, TEAMC).</summary>
    [CreateAssetMenu(menuName = "PartyRoyale/Match Config", fileName = "MatchConfig")]
    public class MatchConfig : ScriptableObject
    {
        public int playersPerMatch = GameInfo.PlayersPerMatch;
        public string localPlayerName = "You";
        public string[] botNames = { "Sumon", "Nusrat", "Tanvir", "Mitu", "Arif", "Joy", "Lina" };
        public string[] botColors = { "#E5484D", "#14A37F", "#F5B82E", "#8E5BD6", "#E2559A", "#2B8FD6", "#E8772E" };
        public string[] teamColors = { "#2F7DE1", "#E8452C", "#14A37F", "#F5B82E" };
        public string roomCodePrefix = "BD-";

        [Header("Round intro (prototype introT = 3.4: 3, 2, 1, then Go! for the last 0.4 s)")]
        public float introSeconds = 3.4f;
        public float goSeconds = 0.4f;
    }
}
