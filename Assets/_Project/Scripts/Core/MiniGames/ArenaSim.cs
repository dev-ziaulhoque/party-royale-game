using System;

namespace PartyRoyale.Core
{
    public struct ArenaBody
    {
        public float X, Y, Vx, Vy;
        public bool Alive;
        /// <summary>Seconds until the next dash is allowed.</summary>
        public float Cooldown;
        /// <summary>Seconds left in the current dash (knockback multiplier active while > 0).</summary>
        public float DashTime;
        /// <summary>Round time when the player fell off.</summary>
        public float DieTime;
    }

    public enum ArenaEventType { Dashed, DashHit, Eliminated, HazardWarning, HazardDriving }

    public struct ArenaEvent
    {
        public ArenaEventType Type;
        public int Player;
        public float X, Y;
    }

    /// <summary>
    /// Arena knockout simulation, a tick-for-tick port of the prototype's mkArena update.
    /// One <see cref="Step"/> = one prototype frame at 60 fps. No Unity objects, no allocations per step.
    /// Seat order is fixed; humans steer through <see cref="SetHumanInput"/>, bots use <see cref="BotBrain"/>.
    /// </summary>
    public sealed class ArenaSim : INetSim
    {
        public const int TicksPerSecond = 60;
        public const float TickDt = 1f / TicksPerSecond;
        const int EventCapacity = 64;

        readonly ArenaConfig c;
        readonly Random rng;
        readonly int[] teams;
        readonly bool[] isBot;
        readonly float[] targetX, targetY, accel;
        readonly bool[] boostQueued;
        readonly int[] sortScratch;

        public readonly ArenaBody[] Bodies;
        public readonly ArenaEvent[] Events = new ArenaEvent[EventCapacity];
        public int EventCount { get; private set; }

        public int PlayerCount => Bodies.Length;
        public float Time { get; private set; }
        public float Radius { get; private set; }
        public float CenterX => c.fieldWidth * 0.5f;
        public float CenterY => c.fieldHeight * 0.5f;
        public ArenaConfig Config => c;

        public bool HazardActive { get; private set; }
        public float HazardX { get; private set; }
        public float HazardY { get; private set; }
        public int HazardDir { get; private set; }
        public float HazardWarn { get; private set; }
        float nextHazard;

        public ArenaSim(ArenaConfig config, int[] teams, bool[] isBot, int seed)
        {
            c = config ? config : throw new ArgumentNullException(nameof(config));
            if (teams == null || isBot == null || teams.Length != isBot.Length) throw new ArgumentException("teams/isBot mismatch");
            int n = teams.Length;
            this.teams = (int[])teams.Clone();
            this.isBot = (bool[])isBot.Clone();
            rng = new Random(seed);
            Bodies = new ArenaBody[n];
            targetX = new float[n];
            targetY = new float[n];
            accel = new float[n];
            boostQueued = new bool[n];
            sortScratch = new int[n];

            for (int i = 0; i < n; i++)
            {
                double a = (double)i / n * 6.2832;
                Bodies[i] = new ArenaBody
                {
                    X = CenterX + (float)Math.Cos(a) * c.spawnRingRadius,
                    Y = CenterY + (float)Math.Sin(a) * c.spawnRingRadius,
                    Alive = true,
                    Cooldown = isBot[i] ? (float)rng.NextDouble() * c.botInitialCooldownMax : 0f,
                };
                targetX[i] = CenterX;
                targetY[i] = CenterY;
                accel[i] = c.playerAccelBase;
            }
            Radius = c.startRadius;
            nextHazard = c.hazardInterval;
        }

        public bool IsBot(int i) => isBot[i];
        public int TeamOf(int i) => teams[i];
        public float MaxTime => c.maxTime;
        public float RemainingTime => Math.Max(0f, c.maxTime - Time);

        public int AliveCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Bodies.Length; i++) if (Bodies[i].Alive) n++;
                return n;
            }
        }

        public bool IsDone => AliveCount <= 1 || Time >= c.maxTime;

        /// <summary>0 = ready, 1 = just used.</summary>
        public float CooldownFraction(int i) => Math.Max(0f, Bodies[i].Cooldown) / c.dashCooldown;

        /// <summary>Steering target (field pixels) and acceleration for a human seat.</summary>
        public void SetHumanInput(int i, float tx, float ty, float acceleration)
        {
            targetX[i] = tx;
            targetY[i] = ty;
            accel[i] = acceleration;
        }

        public static float AccelForSensitivity(ArenaConfig c, int sensitivity) =>
            c.playerAccelBase + sensitivity * c.playerAccelPerSensitivity;

        /// <summary>Queues a dash toward the current target; applied at the start of the next step.</summary>
        public void QueueBoost(int i) => boostQueued[i] = true;

        /// <summary>Dash toward (tx, ty). Fails while cooling down or eliminated.</summary>
        public bool TryDash(int i, float tx, float ty)
        {
            ref var p = ref Bodies[i];
            if (!p.Alive || p.Cooldown > 0f) return false;
            float dx = tx - p.X, dy = ty - p.Y;
            float d = Hypot(dx, dy);
            if (d == 0f) d = 1f;
            p.Vx += dx / d * c.dashImpulse;
            p.Vy += dy / d * c.dashImpulse;
            p.Cooldown = c.dashCooldown;
            p.DashTime = c.dashDuration;
            Emit(ArenaEventType.Dashed, i, p.X, p.Y);
            return true;
        }

        public void Step()
        {
            EventCount = 0;
            const float dt = TickDt;

            for (int i = 0; i < Bodies.Length; i++)
            {
                if (!boostQueued[i]) continue;
                boostQueued[i] = false;
                TryDash(i, targetX[i], targetY[i]);
            }

            Radius = Math.Max(c.minRadius, c.startRadius - Time * c.shrinkPerSecond);
            StepHazard(dt);

            for (int i = 0; i < Bodies.Length; i++)
            {
                ref var p = ref Bodies[i];
                if (!p.Alive) continue;
                if (p.Cooldown > 0f) p.Cooldown -= dt;
                if (p.DashTime > 0f) p.DashTime -= dt;

                float tx, ty, acc;
                if (isBot[i])
                {
                    acc = c.botAccel;
                    if (BotBrain.ArenaTarget(this, i, out tx, out ty, out bool dash) && dash) TryDash(i, tx, ty);
                }
                else
                {
                    tx = targetX[i]; ty = targetY[i]; acc = accel[i];
                }
                Steer(ref p, tx, ty, acc);
            }

            Collide();
            Integrate();
            Time += dt;
        }

        /// <summary>Best to worst: survivors by distance to centre, then the eliminated by later fall first.</summary>
        public int[] Standings()
        {
            var order = new int[Bodies.Length];
            FillStandings(order);
            return order;
        }

        public void FillStandings(int[] order)
        {
            for (int i = 0; i < order.Length; i++) order[i] = i;
            for (int i = 1; i < order.Length; i++)
            {
                int x = order[i], j = i - 1;
                while (j >= 0 && CompareStanding(order[j], x) > 0) { order[j + 1] = order[j]; j--; }
                order[j + 1] = x;
            }
        }

        public float DistanceFromCenter(int i) => Hypot(Bodies[i].X - CenterX, Bodies[i].Y - CenterY);

        internal double NextRandom() => rng.NextDouble();

        // ---------- internals ----------
        int CompareStanding(int a, int b)
        {
            ref var A = ref Bodies[a];
            ref var B = ref Bodies[b];
            if (A.Alive != B.Alive) return A.Alive ? -1 : 1;
            if (A.Alive) return DistanceFromCenter(a).CompareTo(DistanceFromCenter(b));
            return B.DieTime.CompareTo(A.DieTime);
        }

        void StepHazard(float dt)
        {
            if (!HazardActive && Time > nextHazard)
            {
                HazardActive = true;
                HazardDir = rng.NextDouble() < 0.5 ? 1 : -1;
                double spread = rng.NextDouble() * 2 * c.hazardLaneSpread - c.hazardLaneSpread;
                HazardY = CenterY + (float)spread * Radius * c.hazardLaneRadiusFactor;
                HazardX = HazardDir > 0 ? -c.hazardSpawnOffset : c.fieldWidth + c.hazardSpawnOffset;
                HazardWarn = c.hazardWarning;
                Emit(ArenaEventType.HazardWarning, -1, HazardX, HazardY);
            }
            if (!HazardActive) return;

            if (HazardWarn > 0f)
            {
                HazardWarn -= dt;
                if (HazardWarn <= 0f) Emit(ArenaEventType.HazardDriving, -1, HazardX, HazardY);
                return;
            }
            HazardX += HazardDir * c.hazardSpeed * dt;
            for (int i = 0; i < Bodies.Length; i++)
            {
                ref var p = ref Bodies[i];
                if (p.Alive && Math.Abs(p.Y - HazardY) < c.hazardHitHalfHeight && Math.Abs(p.X - HazardX) < c.hazardHitHalfWidth)
                {
                    p.Vx = HazardDir * c.hazardKnockSpeed;
                    p.Vy *= c.hazardVerticalDamping;
                }
            }
            if (HazardX < -c.hazardDespawnOffset || HazardX > c.fieldWidth + c.hazardDespawnOffset)
            {
                HazardActive = false;
                nextHazard = Time + c.hazardInterval;
            }
        }

        void Steer(ref ArenaBody p, float tx, float ty, float acc)
        {
            float dx = tx - p.X, dy = ty - p.Y;
            float d = Hypot(dx, dy);
            if (d == 0f) d = 1f;
            if (d > c.steerDeadzone) { p.Vx += dx / d * acc; p.Vy += dy / d * acc; }
            p.Vx *= c.damping;
            p.Vy *= c.damping;
        }

        void Collide()
        {
            int n = Bodies.Length;
            for (int i = 0; i < n; i++)
            for (int j = i + 1; j < n; j++)
            {
                ref var a = ref Bodies[i];
                ref var b = ref Bodies[j];
                if (!a.Alive || !b.Alive) continue;
                float dx = b.X - a.X, dy = b.Y - a.Y;
                float d = Hypot(dx, dy);
                if (d == 0f) d = 1f;
                if (d >= c.collisionDistance) continue;
                float nx = dx / d, ny = dy / d, f = (c.collisionDistance - d) * c.pushFactor;
                float fa = b.DashTime > 0f ? c.dashKnockbackMultiplier : 1f;
                float fb = a.DashTime > 0f ? c.dashKnockbackMultiplier : 1f;
                a.Vx -= nx * f * fa; a.Vy -= ny * f * fa;
                b.Vx += nx * f * fb; b.Vy += ny * f * fb;
                if (a.DashTime > 0f || b.DashTime > 0f)
                    Emit(ArenaEventType.DashHit, -1, (a.X + b.X) * 0.5f, (a.Y + b.Y) * 0.5f);
            }
        }

        void Integrate()
        {
            for (int i = 0; i < Bodies.Length; i++)
            {
                ref var p = ref Bodies[i];
                if (!p.Alive) continue;
                p.X += p.Vx;
                p.Y += p.Vy;
                if (Hypot(p.X - CenterX, p.Y - CenterY) > Radius + c.edgeMargin)
                {
                    p.Alive = false;
                    p.DieTime = Time;
                    Emit(ArenaEventType.Eliminated, i, p.X, p.Y);
                }
            }
        }

        // ---------- network state sync (INetSim) ----------
        const int GlobalFloats = 8, BodyFloats = 8;
        public int StateSize => GlobalFloats + Bodies.Length * BodyFloats;

        public void ExportState(float[] b)
        {
            b[0] = Time; b[1] = Radius; b[2] = HazardActive ? 1f : 0f; b[3] = HazardX;
            b[4] = HazardY; b[5] = HazardDir; b[6] = HazardWarn; b[7] = nextHazard;
            for (int i = 0; i < Bodies.Length; i++)
            {
                int k = GlobalFloats + i * BodyFloats;
                ref var p = ref Bodies[i];
                b[k] = p.X; b[k + 1] = p.Y; b[k + 2] = p.Vx; b[k + 3] = p.Vy;
                b[k + 4] = p.Alive ? 1f : 0f; b[k + 5] = p.Cooldown; b[k + 6] = p.DashTime; b[k + 7] = p.DieTime;
            }
        }

        public void ImportState(float[] b)
        {
            EventCount = 0;
            Time = b[0]; Radius = b[1]; HazardActive = b[2] > 0.5f; HazardX = b[3];
            HazardY = b[4]; HazardDir = b[5] >= 0f ? 1 : -1; HazardWarn = b[6]; nextHazard = b[7];
            for (int i = 0; i < Bodies.Length; i++)
            {
                int k = GlobalFloats + i * BodyFloats;
                ref var p = ref Bodies[i];
                bool wasAlive = p.Alive, wasDashing = p.DashTime > 0f;
                p.X = b[k]; p.Y = b[k + 1]; p.Vx = b[k + 2]; p.Vy = b[k + 3];
                p.Alive = b[k + 4] > 0.5f; p.Cooldown = b[k + 5]; p.DashTime = b[k + 6]; p.DieTime = b[k + 7];
                if (wasAlive && !p.Alive) Emit(ArenaEventType.Eliminated, i, p.X, p.Y);
                if (!wasDashing && p.DashTime > 0f) Emit(ArenaEventType.Dashed, i, p.X, p.Y);
            }
        }

        public void ApplyInput(int seat, in SeatInput input, int sensitivity)
        {
            if (input.HasTarget) { targetX[seat] = input.TargetX; targetY[seat] = input.TargetY; }
            accel[seat] = AccelForSensitivity(c, sensitivity);
            if (input.Boost) QueueBoost(seat);
        }

        public void SetBot(int seat, bool bot) => isBot[seat] = bot;

        void Emit(ArenaEventType type, int player, float x, float y)
        {
            if (EventCount >= Events.Length) return;
            Events[EventCount++] = new ArenaEvent { Type = type, Player = player, X = x, Y = y };
        }

        static float Hypot(float x, float y) => (float)Math.Sqrt(x * x + y * y);
    }
}
