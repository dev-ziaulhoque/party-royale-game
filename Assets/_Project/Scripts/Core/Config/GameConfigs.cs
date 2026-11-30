using UnityEngine;

namespace PartyRoyale.Core
{
    /// <summary>One asset that points at every config, so a bootstrapper needs a single reference.</summary>
    [CreateAssetMenu(menuName = "PartyRoyale/Game Configs", fileName = "GameConfigs")]
    public class GameConfigs : ScriptableObject
    {
        public EconomyConfig economy;
        public ScoringConfig scoring;
        public MatchConfig match;
        public LocalizationTable localization;
        public ArenaConfig arena;
        public RaceConfig race;
        public BazarConfig bazar;
    }
}
