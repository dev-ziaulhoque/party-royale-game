using UnityEngine;

namespace PartyRoyale.Core
{
    /// <summary>Points per round placement (prototype PTS). Tune in Assets/_Project/Config/ScoringConfig.asset.</summary>
    [CreateAssetMenu(menuName = "PartyRoyale/Scoring Config", fileName = "ScoringConfig")]
    public class ScoringConfig : ScriptableObject
    {
        public int[] rankPoints = { 10, 8, 6, 5, 4, 3, 2, 1 };
    }
}
