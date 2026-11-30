using System;

namespace PartyRoyale.Core
{
    public enum BazarItemType { Fish, Mango, Rotten }

    public struct BazarItem
    {
        public bool Active;
        public float X, Y, Life;
        public BazarItemType Type;
        public int Value;
        /// <summary>Changes every time the slot is reused, so a bot can tell its target is gone.</summary>
        public int Serial;
    }

    public struct BazarPlayer
    {
        public float X, Y, Vx, Vy;
        public int Score, Collected;
        public float Boost, Cooldown;
        public int TargetSlot, TargetSerial;
        public float Retarget;
    }

    public struct BazarEvent
    {
        public int Player;
        public BazarItemType Type;
        public int Value;
        public float X, Y;
    }

    /// <summary>
    /// Bazar rush, port of prototype mkBazar: keep 13 items on the field, items expire after 9 s,
    /// hilsa +3, mango +1, rotten -2 (score never below 0). Fixed 60 Hz step; no allocations per step.
    /// </summary>
    public sealed class BazarSim : INetSim
    {
        public const float TickDt = 1f / 60f;
        public const float FieldWidth = 340f, FieldHeight = 470f;
        const int EventCapacity = 32;

        readonly BazarConfig c;
        readonly Random rng;
        readonly bool[] isBot;
        readonly float[] targetX, targetY, accel;
        readonly bool[] boostQueued;
        int serial;

        public readonly BazarPlayer[] Players;
        public readonly BazarItem[] Items;
        public readonly BazarEvent[] Pickups = new BazarEvent[EventCapacity];
        public int PickupCount { get; private set; }
        public float Time { get; private set; }
        public BazarConfig Config => c;
        public int PlayerCount => Players.Length;
        public float CenterX => FieldWidth * 0.5f;
        public float CenterY => FieldHeight * 0.5f;

        public BazarSim(BazarConfig config, bool[] isBot, int seed)
        {
            c = config ? config : throw new ArgumentNullException(nameof(config));
            this.isBot = (bool[])isBot.Clone();
            rng = new Random(seed);
            int n = isBot.Length;
            Players = new BazarPlayer[n];
            targetX = new float[n];
            targetY = new float[n];
            accel = new float[n];
            boostQueued = new bool[n];
            Items = new BazarItem[Math.Max(c.itemCapacity, c.itemsOnField)];
            for (int i = 0; i < n; i++)
            {
                double a = (double)i / n * 6.2832;
                Players[i] = new BazarPlayer
                {
                    X = CenterX + (float)Math.Cos(a) * c.spawnRadiusX,
                    Y = CenterY + (float)Math.Sin(a) * c.spawnRadiusY,
                    Cooldown = isBot[i] ? (float)rng.NextDouble() * c.botInitialCooldownMax : 0f,
                    TargetSlot = -1,
                };
                targetX[i] = CenterX;
                targetY[i] = CenterY;
                accel[i] = c.playerAccelBase;
            }
        }

        public bool IsBot(int i) => isBot[i];
        public float MaxTime => c.maxTime;
        public bool IsDone => Time >= c.maxTime;
        public float CooldownFraction(int i) => Math.Max(0f, Players[i].Cooldown) / c.boostCooldown;

        public static float AccelForSensitivity(BazarConfig c, int sensitivity) =>
            c.playerAccelBase + sensitivity * c.playerAccelPerSensitivity;

        public void SetHumanInput(int i, float tx, float ty, float acceleration)
        {
            targetX[i] = tx; targetY[i] = ty; accel[i] = acceleration;
        }

        public void QueueBoost(int i) => boostQueued[i] = true;

        public bool TryBoost(int i)
        {
            ref var p = ref Players[i];
            if (p.Cooldown > 0f) return false;
            p.Boost = c.boostDuration;
            p.Cooldown = c.boostCooldown;
            return true;
        }

        public int ActiveItemCount
        {
            get
            {
                int n = 0;
                for (int k = 0; k < Items.Length; k++) if (Items[k].Active) n++;
                return n;
            }
        }

        public void Step()
        {
            PickupCount = 0;
            const float dt = TickDt;
            for (int i = 0; i < Players.Length; i++)
                if (boostQueued[i]) { boostQueued[i] = false; TryBoost(i); }

            int active = ActiveItemCount;
            for (int k = 0; k < Items.Length && active < c.itemsOnField; k++)
                if (!Items[k].Active) { SpawnItem(k); active++; }

            for (int k = 0; k < Items.Length; k++)
            {
                if (!Items[k].Active) continue;
                Items[k].Life -= dt;
                if (Items[k].Life <= 0f) Items[k].Active = false;
            }

            for (int i = 0; i < Players.Length; i++)
            {
                ref var p = ref Players[i];
                if (p.Cooldown > 0f) p.Cooldown -= dt;
                if (p.Boost > 0f) p.Boost -= dt;
                float boostMul = p.Boost > 0f ? c.boostAccelMultiplier : 1f;
                float tx, ty, acc;
                if (isBot[i])
                {
                    BotBrain.BazarTarget(this, i, dt, out tx, out ty);
                    acc = c.botAccel * boostMul;
                    if (p.Cooldown <= 0f && rng.NextDouble() < c.botBoostChancePerSecond * dt)
                    {
                        p.Boost = c.boostDuration;
                        p.Cooldown = c.boostCooldown;
                    }
                }
                else
                {
                    tx = targetX[i]; ty = targetY[i]; acc = accel[i] * boostMul;
                }

                Steer(ref p, tx, ty, acc, p.Boost > 0f ? c.boostSpeedCap : c.speedCap);
                p.X = Clamp(p.X + p.Vx, c.bodyMargin, FieldWidth - c.bodyMargin);
                p.Y = Clamp(p.Y + p.Vy, c.bodyMargin, FieldHeight - c.bodyMargin);

                for (int k = Items.Length - 1; k >= 0; k--)
                {
                    ref var it = ref Items[k];
                    if (!it.Active) continue;
                    float dx = it.X - p.X, dy = it.Y - p.Y;
                    if (dx * dx + dy * dy >= c.pickupRadius * c.pickupRadius) continue;
                    p.Score = Math.Max(0, p.Score + it.Value);
                    if (it.Value > 0) p.Collected++;
                    if (PickupCount < Pickups.Length)
                        Pickups[PickupCount++] = new BazarEvent { Player = i, Type = it.Type, Value = it.Value, X = it.X, Y = it.Y };
                    it.Active = false;
                }
            }
            Time += dt;
        }

        /// <summary>Score desc, then items collected desc, then seat index (prototype rule).</summary>
        public int[] Standings()
        {
            var order = new int[Players.Length];
            for (int i = 0; i < order.Length; i++) order[i] = i;
            for (int i = 1; i < order.Length; i++)
            {
                int x = order[i], j = i - 1;
                while (j >= 0 && Compare(order[j], x) > 0) { order[j + 1] = order[j]; j--; }
                order[j + 1] = x;
            }
            return order;
        }

        // ---------- network state sync (INetSim) ----------
        const int PlayerFloats = 8, ItemFloats = 6;
        public int StateSize => 1 + Players.Length * PlayerFloats + Items.Length * ItemFloats;

        public void ExportState(float[] b)
        {
            b[0] = Time;
            int k = 1;
            for (int i = 0; i < Players.Length; i++, k += PlayerFloats)
            {
                ref var p = ref Players[i];
                b[k] = p.X; b[k + 1] = p.Y; b[k + 2] = p.Vx; b[k + 3] = p.Vy;
                b[k + 4] = p.Score; b[k + 5] = p.Collected; b[k + 6] = p.Boost; b[k + 7] = p.Cooldown;
            }
            for (int j = 0; j < Items.Length; j++, k += ItemFloats)
            {
                ref var it = ref Items[j];
                b[k] = it.Active ? 1f : 0f; b[k + 1] = it.X; b[k + 2] = it.Y; b[k + 3] = it.Life;
                b[k + 4] = (int)it.Type; b[k + 5] = it.Serial;
            }
        }

        public void ImportState(float[] b)
        {
            PickupCount = 0;
            Time = b[0];
            int k = 1;
            for (int i = 0; i < Players.Length; i++, k += PlayerFloats)
            {
                ref var p = ref Players[i];
                p.X = b[k]; p.Y = b[k + 1]; p.Vx = b[k + 2]; p.Vy = b[k + 3];
                p.Score = (int)b[k + 4]; p.Collected = (int)b[k + 5]; p.Boost = b[k + 6]; p.Cooldown = b[k + 7];
            }
            for (int j = 0; j < Items.Length; j++, k += ItemFloats)
            {
                ref var it = ref Items[j];
                bool wasActive = it.Active;
                float oldX = it.X, oldY = it.Y, oldLife = it.Life;
                var oldType = it.Type;
                int oldSerial = it.Serial;
                it.Active = b[k] > 0.5f; it.X = b[k + 1]; it.Y = b[k + 2]; it.Life = b[k + 3];
                it.Type = (BazarItemType)(int)b[k + 4]; it.Value = ValueOf(it.Type); it.Serial = (int)b[k + 5];
                // An item that vanished (or was replaced) before expiring was picked up: credit the nearest player.
                if (wasActive && (!it.Active || it.Serial != oldSerial) && oldLife > 0.2f && PickupCount < Pickups.Length)
                {
                    int who = NearestPlayer(oldX, oldY);
                    if (who >= 0)
                        Pickups[PickupCount++] = new BazarEvent { Player = who, Type = oldType, Value = ValueOf(oldType), X = oldX, Y = oldY };
                }
            }
        }

        int NearestPlayer(float x, float y)
        {
            int best = -1;
            float bestD = (c.pickupRadius * 2.5f) * (c.pickupRadius * 2.5f);
            for (int i = 0; i < Players.Length; i++)
            {
                float dx = Players[i].X - x, dy = Players[i].Y - y, d = dx * dx + dy * dy;
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        public void ApplyInput(int seat, in SeatInput input, int sensitivity)
        {
            if (input.HasTarget) { targetX[seat] = input.TargetX; targetY[seat] = input.TargetY; }
            accel[seat] = AccelForSensitivity(c, sensitivity);
            if (input.Boost) QueueBoost(seat);
        }

        public void SetBot(int seat, bool bot) => isBot[seat] = bot;

        int Compare(int a, int b)
        {
            if (Players[a].Score != Players[b].Score) return Players[b].Score.CompareTo(Players[a].Score);
            if (Players[a].Collected != Players[b].Collected) return Players[b].Collected.CompareTo(Players[a].Collected);
            return a.CompareTo(b);
        }

        /// <summary>Places an item for tests and tools.</summary>
        public void PlaceItem(int slot, float x, float y, BazarItemType type)
        {
            Items[slot] = new BazarItem
            {
                Active = true, X = x, Y = y, Life = c.itemLife, Type = type, Value = ValueOf(type), Serial = ++serial,
            };
        }

        public int ValueOf(BazarItemType t) =>
            t == BazarItemType.Fish ? c.fishValue : t == BazarItemType.Mango ? c.mangoValue : c.rottenValue;

        void SpawnItem(int slot)
        {
            double r = rng.NextDouble();
            var type = r < c.rottenChance ? BazarItemType.Rotten : r < c.rottenChance + c.fishChance ? BazarItemType.Fish : BazarItemType.Mango;
            float x = c.itemMarginX + (float)rng.NextDouble() * (FieldWidth - 2 * c.itemMarginX);
            float y = c.itemMarginY + (float)rng.NextDouble() * (FieldHeight - 2 * c.itemMarginY);
            PlaceItem(slot, x, y, type);
        }

        void Steer(ref BazarPlayer p, float tx, float ty, float acc, float cap)
        {
            float dx = tx - p.X, dy = ty - p.Y;
            float d = (float)Math.Sqrt(dx * dx + dy * dy);
            if (d == 0f) d = 1f;
            if (d > c.steerDeadzone) { p.Vx += dx / d * acc; p.Vy += dy / d * acc; }
            p.Vx *= c.damping;
            p.Vy *= c.damping;
            float s = (float)Math.Sqrt(p.Vx * p.Vx + p.Vy * p.Vy);
            if (s > cap) { p.Vx *= cap / s; p.Vy *= cap / s; }
        }

        static float Clamp(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;
    }
}
