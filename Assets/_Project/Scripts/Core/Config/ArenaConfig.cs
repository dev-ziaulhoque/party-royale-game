using UnityEngine;

namespace PartyRoyale.Core
{
    /// <summary>
    /// Arena knockout tuning. Units are the prototype's canvas pixels (340 x 470 field) and the
    /// simulation runs at a fixed 60 ticks per second, so "per tick" values equal the prototype's
    /// per-frame values. Defaults: reference/index.html mkArena, steer, myAcc.
    /// </summary>
    [CreateAssetMenu(menuName = "PartyRoyale/Arena Config", fileName = "ArenaConfig")]
    public class ArenaConfig : ScriptableObject
    {
        [Header("Field")]
        public float fieldWidth = 340f;
        public float fieldHeight = 470f;
        public float spawnRingRadius = 84f;

        [Header("Round")]
        public float maxTime = 48f;
        public float startRadius = 150f;
        public float shrinkPerSecond = 3.2f;
        public float minRadius = 42f;
        [Tooltip("A player is out when their centre is this far past the edge.")]
        public float edgeMargin = 5f;
        [Tooltip("Platform edge turns red below this radius (visual).")]
        public float dangerRadius = 90f;

        [Header("Movement (per tick)")]
        public float damping = 0.9f;
        public float steerDeadzone = 5f;
        public float playerAccelBase = 0.2f;
        public float playerAccelPerSensitivity = 0.028f;
        public float botAccel = 0.2f;

        [Header("Collisions")]
        [Tooltip("Players push apart when centres are closer than this (2 x radius).")]
        public float collisionDistance = 24f;
        public float pushFactor = 0.5f;
        [Tooltip("Push multiplier received from a dashing player.")]
        public float dashKnockbackMultiplier = 2.6f;

        [Header("Boost = dash")]
        public float dashImpulse = 8f;
        public float dashCooldown = 3f;
        public float dashDuration = 0.3f;

        [Header("Bots")]
        public float botEdgeMargin = 24f;
        public float botDashRange = 48f;
        public float botDashChancePerTick = 0.025f;
        public float botDodgeBand = 46f;
        public float botDodgeOffset = 40f;
        public float botInitialCooldownMax = 3f;

        [Header("Rickshaw hazard")]
        public float hazardInterval = 7f;
        public float hazardWarning = 1.3f;
        public float hazardSpeed = 300f;
        public float hazardSpawnOffset = 40f;
        public float hazardDespawnOffset = 50f;
        [Tooltip("Lane y = centre + (rand * 2 - 1) * laneSpread * radius * laneRadiusFactor.")]
        public float hazardLaneSpread = 0.6f;
        public float hazardLaneRadiusFactor = 0.8f;
        public float hazardHitHalfHeight = 18f;
        public float hazardHitHalfWidth = 34f;
        public float hazardKnockSpeed = 6f;
        public float hazardVerticalDamping = 0.5f;

        [Header("Effects (visual only)")]
        public float dashHitParticleChance = 0.3f;
        public int dashHitParticles = 3;
        public float dashHitParticleSpeed = 50f;
        public int eliminationParticles = 10;
        public float eliminationParticleSpeed = 70f;
        public float particleLife = 0.5f;
        public float trailLife = 0.45f;
        public float trailChanceHigh = 0.6f;
        public float trailChanceMed = 0.3f;
        public int particleCap = 160;
    }
}
