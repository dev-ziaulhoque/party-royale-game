using System;

namespace PartyRoyale.Core
{
    /// <summary>
    /// Bot decisions ported from the prototype, one method per mini-game.
    /// </summary>
    public static class BotBrain
    {
        /// <summary>
        /// Arena (prototype mkArena bot branch), in priority order:
        /// 1. rickshaw lane within dodge band → move away from the lane;
        /// 2. near the edge → go to centre;
        /// 3. chase the nearest living non-teammate, dashing at it sometimes when close;
        /// 4. otherwise go to centre.
        /// Returns true when a target was produced (always, for a living bot).
        /// </summary>
        public static bool ArenaTarget(ArenaSim sim, int self, out float tx, out float ty, out bool dash)
        {
            var c = sim.Config;
            var bodies = sim.Bodies;
            ref var p = ref bodies[self];
            dash = false;
            tx = sim.CenterX;
            ty = sim.CenterY;
            if (!p.Alive) return false;

            int best = -1;
            float bestDist = float.MaxValue;
            for (int j = 0; j < bodies.Length; j++)
            {
                if (j == self || !bodies[j].Alive || sim.TeamOf(j) == sim.TeamOf(self)) continue;
                float d = Dist(bodies[j].X - p.X, bodies[j].Y - p.Y);
                if (d < bestDist) { bestDist = d; best = j; }
            }

            float fromCenter = Dist(p.X - sim.CenterX, p.Y - sim.CenterY);
            if (sim.HazardActive && Math.Abs(p.Y - sim.HazardY) < c.botDodgeBand)
            {
                tx = p.X;
                ty = p.Y + (p.Y > sim.HazardY ? c.botDodgeOffset : -c.botDodgeOffset);
            }
            else if (fromCenter > sim.Radius - c.botEdgeMargin)
            {
                // centre (defaults)
            }
            else if (best >= 0)
            {
                tx = bodies[best].X;
                ty = bodies[best].Y;
                if (bestDist < c.botDashRange && sim.NextRandom() < c.botDashChancePerTick) dash = true;
            }
            return true;
        }

        /// <summary>
        /// Race (prototype mkRace bot branch): random mishaps (slow or stop) and random boosts, per second
        /// chances scaled by dt. Bots do not steer lanes. Returns true if the bot boosted this tick.
        /// </summary>
        public static bool RaceTick(RaceSim sim, int self, Random rng, float dt)
        {
            var c = sim.Config;
            ref var r = ref sim.Runners[self];
            if (rng.NextDouble() < c.botMishapChancePerSecond * dt && r.Slow <= 0f && r.Stop <= 0f)
            {
                if (rng.NextDouble() < c.botMishapSlowShare) r.Slow = c.botSlowDuration;
                else r.Stop = c.botStopDuration;
            }
            if (r.Cooldown <= 0f && rng.NextDouble() < c.botBoostChancePerSecond * dt)
            {
                r.Boost = c.botBoostDuration;
                r.Cooldown = c.boostCooldown;
                return true;
            }
            return false;
        }

        /// <summary>
        /// Bazar (prototype mkBazar bot branch): every 0.5 s, or when the target is gone, pick the good item
        /// with the lowest (distance - value * 10). Rotten items are never targeted. No item → centre.
        /// </summary>
        public static void BazarTarget(BazarSim sim, int self, float dt, out float tx, out float ty)
        {
            var c = sim.Config;
            ref var p = ref sim.Players[self];
            var items = sim.Items;
            p.Retarget -= dt;
            bool gone = p.TargetSlot < 0 || !items[p.TargetSlot].Active || items[p.TargetSlot].Serial != p.TargetSerial;
            if (p.Retarget <= 0f || gone)
            {
                int best = -1;
                float bestScore = float.MaxValue;
                for (int k = 0; k < items.Length; k++)
                {
                    if (!items[k].Active || items[k].Value <= 0) continue;
                    float s = Dist(items[k].X - p.X, items[k].Y - p.Y) - items[k].Value * c.botValueWeight;
                    if (s < bestScore) { bestScore = s; best = k; }
                }
                p.TargetSlot = best;
                p.TargetSerial = best >= 0 ? items[best].Serial : 0;
                p.Retarget = c.botRetargetSeconds;
            }
            if (p.TargetSlot >= 0 && items[p.TargetSlot].Active && items[p.TargetSlot].Serial == p.TargetSerial)
            {
                tx = items[p.TargetSlot].X;
                ty = items[p.TargetSlot].Y;
            }
            else
            {
                tx = sim.CenterX;
                ty = sim.CenterY;
            }
        }

        static float Dist(float x, float y) => (float)Math.Sqrt(x * x + y * y);
    }
}
