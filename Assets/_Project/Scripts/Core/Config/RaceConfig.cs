using UnityEngine;

namespace PartyRoyale.Core
{
    /// <summary>
    /// Rickshaw race tuning (prototype mkRace). Distance is in race units, speeds in units/second,
    /// lanes are 0..1 across the road. Chances are per second.
    /// </summary>
    [CreateAssetMenu(menuName = "PartyRoyale/Race Config", fileName = "RaceConfig")]
    public class RaceConfig : ScriptableObject
    {
        [Header("Round")]
        public float goal = 118f;
        public float maxTime = 24f;

        [Header("Speed")]
        public float playerBaseSpeed = 5f;
        public float botBaseSpeedMin = 4.4f;
        public float botBaseSpeedRange = 0.85f;
        public float boostMultiplier = 1.7f;
        [Tooltip("Speed multiplier while slowed (pothole/puddle): 0.45 = 55% slower.")]
        public float slowMultiplier = 0.45f;

        [Header("Boost")]
        public float playerBoostDuration = 1.6f;
        public float botBoostDuration = 1.4f;
        public float boostCooldown = 3.5f;
        public float botInitialCooldownMax = 3f;

        [Header("Obstacles (hit the human players)")]
        public float playerSlowDuration = 1f;
        public float playerStopDuration = 1f;
        public float obstacleStart = 16f;
        public float obstacleGapMin = 7f;
        public float obstacleGapRange = 5f;
        public float obstacleEndPadding = 10f;
        public float obstacleLaneMin = 0.12f;
        public float obstacleLaneRange = 0.76f;
        public float hitDistance = 0.75f;
        public float hitLaneWidth = 0.11f;

        [Header("Steering")]
        public float laneMin = 0.1f;
        public float laneMax = 0.9f;

        [Header("Bots (random mishaps instead of obstacles)")]
        public float botMishapChancePerSecond = 0.13f;
        [Tooltip("Share of mishaps that slow (the rest stop).")]
        public float botMishapSlowShare = 0.5f;
        public float botSlowDuration = 0.9f;
        public float botStopDuration = 0.6f;
        public float botBoostChancePerSecond = 0.3f;

        [Header("View")]
        [Tooltip("Field pixels per race unit when drawing the road.")]
        public float pixelsPerDistance = 24f;
        [Tooltip("Your rickshaw is drawn this many pixels above the bottom of the field.")]
        public float playerRowFromBottom = 110f;
    }
}
