using UnityEngine;

namespace PartyRoyale.Core
{
    /// <summary>
    /// Bazar rush tuning (prototype mkBazar). Field pixels; movement values are per 60 Hz tick
    /// (prototype per-frame); times and chances are per second.
    /// </summary>
    [CreateAssetMenu(menuName = "PartyRoyale/Bazar Config", fileName = "BazarConfig")]
    public class BazarConfig : ScriptableObject
    {
        [Header("Round")]
        public float maxTime = 28f;
        public float spawnRadiusX = 100f;
        public float spawnRadiusY = 130f;

        [Header("Items")]
        public int itemsOnField = 13;
        public int itemCapacity = 32;
        public float itemLife = 9f;
        [Tooltip("Items blink during their last seconds (visual).")]
        public float itemBlinkTime = 2f;
        [Tooltip("Chance an item is rotten; then fish share; the rest are mangoes.")]
        public float rottenChance = 0.2f;
        public float fishChance = 0.3f;
        public int fishValue = 3;
        public int mangoValue = 1;
        public int rottenValue = -2;
        public float itemMarginX = 30f;
        public float itemMarginY = 40f;
        public float pickupRadius = 18f;

        [Header("Movement (per tick)")]
        public float bodyMargin = 12f;
        public float damping = 0.9f;
        public float steerDeadzone = 5f;
        public float playerAccelBase = 0.2f;
        public float playerAccelPerSensitivity = 0.028f;
        public float botAccel = 0.2f;
        public float speedCap = 3.6f;

        [Header("Boost = speed burst")]
        public float boostDuration = 1.8f;
        public float boostCooldown = 3.5f;
        public float boostAccelMultiplier = 1.8f;
        public float boostSpeedCap = 6.5f;

        [Header("Bots")]
        public float botRetargetSeconds = 0.5f;
        [Tooltip("Bots prefer items by distance - value * weight.")]
        public float botValueWeight = 10f;
        public float botBoostChancePerSecond = 0.12f;
        public float botInitialCooldownMax = 3f;

        [Header("Effects (visual only)")]
        public int pickupParticles = 8;
        public float pickupParticleSpeed = 60f;
        public float popLife = 0.8f;
        public float popRise = 30f;
    }
}
