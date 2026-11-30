using PartyRoyale.Core;
using UnityEngine;

namespace PartyRoyale.MiniGames
{
    /// <summary>One road obstacle; shows the child for its type (pothole, puddle, cow).</summary>
    public class RaceObstacleView : MonoBehaviour
    {
        public GameObject pothole;
        public GameObject puddle;
        public GameObject cow;

        RaceObstacleType shown = (RaceObstacleType)(-1);

        public void SetType(RaceObstacleType type)
        {
            if (type == shown) return;
            shown = type;
            pothole.SetActive(type == RaceObstacleType.Pothole);
            puddle.SetActive(type == RaceObstacleType.Puddle);
            cow.SetActive(type == RaceObstacleType.Cow);
        }
    }
}
