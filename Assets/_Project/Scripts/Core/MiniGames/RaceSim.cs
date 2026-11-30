using System;

namespace PartyRoyale.Core
{
    public enum RaceObstacleType { Pothole, Cow, Puddle }

    public struct RaceRunner
    {
        public float Distance;
        public float Lane;
        public float BaseSpeed;
        public float Slow, Stop, Boost, Cooldown;
    }

    public struct RaceObstacle
    {
        public float Distance;
        public float Lane;
        public RaceObstacleType Type;
    }

    public enum RaceEventType { Boosted, HitSlow, HitStop }

    public struct RaceEvent
    {
        public RaceEventType Type;
        public int Player;
        public int Obstacle;
    }

    /// <summary>
    /// Rickshaw race, port of prototype mkRace. Humans steer lanes and hit obstacles; bots have random
    /// mishaps and boosts (as in the prototype). Fixed 60 Hz step, no allocations per step.
    /// </summary>
    public sealed class RaceSim : INetSim
    {
        public const float TickDt = 1f / 60f;
        /// <summary>Field width in pixels; a pointer x divided by this is the lane.</summary>
        public const float FieldWidth = 340f;
        const int EventCapacity = 32;

        readonly RaceConfig c;
        readonly Random rng;
        readonly bool[] isBot;
        readonly bool[] boostQueued;
        readonly bool[] hit; // [obstacle * players + player]

        public readonly RaceRunner[] Runners;
        public readonly RaceObstacle[] Obstacles;
        public readonly RaceEvent[] Events = new RaceEvent[EventCapacity];
        public int EventCount { get; private set; }
        public float Time { get; private set; }
        public RaceConfig Config => c;
        public int PlayerCount => Runners.Length;

        public RaceSim(RaceConfig config, bool[] isBot, int seed)
        {
            c = config ? config : throw new ArgumentNullException(nameof(config));
            this.isBot = (bool[])isBot.Clone();
            rng = new Random(seed);
            int n = isBot.Length;
            Runners = new RaceRunner[n];
            boostQueued = new bool[n];
            for (int i = 0; i < n; i++)
            {
                Runners[i] = new RaceRunner
                {
                    Lane = 0.5f,
                    Cooldown = isBot[i] ? (float)rng.NextDouble() * c.botInitialCooldownMax : 0f,
                    BaseSpeed = isBot[i] ? c.botBaseSpeedMin + (float)rng.NextDouble() * c.botBaseSpeedRange : c.playerBaseSpeed,
                };
            }

            int count = 0;
            for (double d = c.obstacleStart; d < c.goal + c.obstacleEndPadding; d += c.obstacleGapMin + c.obstacleGapRange * 0.5) count++;
            var list = new RaceObstacle[count * 2 + 4];
            int k = 0;
            float dist = c.obstacleStart;
            while (dist < c.goal + c.obstacleEndPadding && k < list.Length)
            {
                list[k++] = new RaceObstacle
                {
                    Distance = dist,
                    Lane = c.obstacleLaneMin + (float)rng.NextDouble() * c.obstacleLaneRange,
                    Type = (RaceObstacleType)rng.Next(3),
                };
                dist += c.obstacleGapMin + (float)rng.NextDouble() * c.obstacleGapRange;
            }
            Obstacles = new RaceObstacle[k];
            Array.Copy(list, Obstacles, k);
            hit = new bool[k * n];
        }

        public bool IsBot(int i) => isBot[i];
        public float MaxTime => c.maxTime;

        public bool IsDone
        {
            get
            {
                if (Time >= c.maxTime) return true;
                for (int i = 0; i < Runners.Length; i++) if (Runners[i].Distance >= c.goal) return true;
                return false;
            }
        }

        public float CooldownFraction(int i) => Math.Max(0f, Runners[i].Cooldown) / c.boostCooldown;

        /// <summary>Lane from the pointer: 0..1 across the field, clamped to the road.</summary>
        public void SetHumanLane(int i, float lane01) =>
            Runners[i].Lane = Math.Max(c.laneMin, Math.Min(c.laneMax, lane01));

        public void QueueBoost(int i) => boostQueued[i] = true;

        public bool TryBoost(int i)
        {
            ref var r = ref Runners[i];
            if (r.Cooldown > 0f) return false;
            r.Boost = isBot[i] ? c.botBoostDuration : c.playerBoostDuration;
            r.Cooldown = c.boostCooldown;
            Emit(RaceEventType.Boosted, i, -1);
            return true;
        }

        public bool HasHit(int obstacle, int player) => hit[obstacle * Runners.Length + player];

        /// <summary>1-based race position of a player (ties keep seat order).</summary>
        public int PositionOf(int player)
        {
            int pos = 1;
            float d = Runners[player].Distance;
            for (int i = 0; i < Runners.Length; i++)
            {
                if (i == player) continue;
                float o = Runners[i].Distance;
                if (o > d || (o == d && i < player)) pos++;
            }
            return pos;
        }

        public void Step()
        {
            EventCount = 0;
            const float dt = TickDt;
            for (int i = 0; i < Runners.Length; i++)
                if (boostQueued[i]) { boostQueued[i] = false; TryBoost(i); }

            for (int i = 0; i < Runners.Length; i++)
            {
                ref var r = ref Runners[i];
                if (r.Cooldown > 0f) r.Cooldown -= dt;
                if (r.Slow > 0f) r.Slow -= dt;
                if (r.Stop > 0f) r.Stop -= dt;
                if (r.Boost > 0f) r.Boost -= dt;
                if (isBot[i] && BotBrain.RaceTick(this, i, rng, dt)) Emit(RaceEventType.Boosted, i, -1);

                float sp = r.BaseSpeed * (r.Boost > 0f ? c.boostMultiplier : 1f);
                if (r.Slow > 0f) sp *= c.slowMultiplier;
                if (r.Stop > 0f) sp = 0f;
                r.Distance += sp * dt;
            }

            for (int i = 0; i < Runners.Length; i++)
            {
                if (isBot[i]) continue;
                ref var r = ref Runners[i];
                for (int o = 0; o < Obstacles.Length; o++)
                {
                    int h = o * Runners.Length + i;
                    if (hit[h]) continue;
                    var ob = Obstacles[o];
                    if (Math.Abs(ob.Distance - r.Distance) < c.hitDistance && Math.Abs(ob.Lane - r.Lane) < c.hitLaneWidth)
                    {
                        hit[h] = true;
                        if (ob.Type == RaceObstacleType.Cow) { r.Stop = c.playerStopDuration; Emit(RaceEventType.HitStop, i, o); }
                        else { r.Slow = c.playerSlowDuration; Emit(RaceEventType.HitSlow, i, o); }
                    }
                }
            }
            Time += dt;
        }

        /// <summary>Farthest first; ties keep seat order (stable, like the prototype's sort).</summary>
        public int[] Standings()
        {
            var order = new int[Runners.Length];
            for (int i = 0; i < order.Length; i++) order[i] = i;
            for (int i = 1; i < order.Length; i++)
            {
                int x = order[i], j = i - 1;
                while (j >= 0 && Runners[order[j]].Distance < Runners[x].Distance) { order[j + 1] = order[j]; j--; }
                order[j + 1] = x;
            }
            return order;
        }

        // ---------- network state sync (INetSim) ----------
        const int RunnerFloats = 7;
        public int StateSize => 1 + Runners.Length * RunnerFloats;

        public void ExportState(float[] b)
        {
            b[0] = Time;
            for (int i = 0; i < Runners.Length; i++)
            {
                int k = 1 + i * RunnerFloats;
                ref var r = ref Runners[i];
                b[k] = r.Distance; b[k + 1] = r.Lane; b[k + 2] = r.BaseSpeed; b[k + 3] = r.Slow;
                b[k + 4] = r.Stop; b[k + 5] = r.Boost; b[k + 6] = r.Cooldown;
            }
        }

        public void ImportState(float[] b)
        {
            EventCount = 0;
            Time = b[0];
            for (int i = 0; i < Runners.Length; i++)
            {
                int k = 1 + i * RunnerFloats;
                ref var r = ref Runners[i];
                bool wasSlow = r.Slow > 0f, wasStop = r.Stop > 0f, wasBoost = r.Boost > 0f;
                r.Distance = b[k]; r.Lane = b[k + 1]; r.BaseSpeed = b[k + 2]; r.Slow = b[k + 3];
                r.Stop = b[k + 4]; r.Boost = b[k + 5]; r.Cooldown = b[k + 6];
                if (!wasStop && r.Stop > 0f) Emit(RaceEventType.HitStop, i, -1);
                else if (!wasSlow && r.Slow > 0f) Emit(RaceEventType.HitSlow, i, -1);
                if (!wasBoost && r.Boost > 0f) Emit(RaceEventType.Boosted, i, -1);
            }
        }

        public void ApplyInput(int seat, in SeatInput input, int sensitivity)
        {
            if (input.HasTarget) SetHumanLane(seat, input.TargetX / FieldWidth);
            if (input.Boost) QueueBoost(seat);
        }

        public void SetBot(int seat, bool bot) => isBot[seat] = bot;

        void Emit(RaceEventType type, int player, int obstacle)
        {
            if (EventCount >= Events.Length) return;
            Events[EventCount++] = new RaceEvent { Type = type, Player = player, Obstacle = obstacle };
        }
    }
}
