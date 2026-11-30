using System;

namespace PartyRoyale.Core
{
    /// <summary>
    /// Bot decisions ported from the prototype. Race and Bazar behaviours are added in Phase 3.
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

        static float Dist(float x, float y) => (float)Math.Sqrt(x * x + y * y);
    }
}
