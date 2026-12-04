using System;
using System.Collections.Generic;

namespace Depthbound.Logic
{
    /// <summary>
    /// Field of view by ray casting: a Bresenham line goes from the viewer to every cell on the
    /// edge of the view square, and stops at the first wall (the wall itself is visible).
    /// Simple, symmetric enough for gameplay, and O(r^2) per call.
    /// </summary>
    public static class FieldOfView
    {
        public static HashSet<Pos> Compute(TileMap map, Pos origin, int radius)
        {
            var visible = new HashSet<Pos> { origin };
            int r2 = radius * radius;

            for (int i = -radius; i <= radius; i++)
            {
                Cast(map, origin, new Pos(origin.X + i, origin.Y + radius), r2, visible);
                Cast(map, origin, new Pos(origin.X + i, origin.Y - radius), r2, visible);
                Cast(map, origin, new Pos(origin.X + radius, origin.Y + i), r2, visible);
                Cast(map, origin, new Pos(origin.X - radius, origin.Y + i), r2, visible);
            }

            return visible;
        }

        static void Cast(TileMap map, Pos origin, Pos target, int radiusSquared, HashSet<Pos> visible)
        {
            foreach (var p in Line(origin, target))
            {
                if (p == origin) continue;
                if (!map.InBounds(p) || p.DistanceSquared(origin) > radiusSquared) break;
                visible.Add(p);
                if (map.BlocksSight(p)) break;
            }
        }

        public static bool HasLineOfSight(TileMap map, Pos from, Pos to)
        {
            foreach (var p in Line(from, to))
            {
                if (p == to) return true;
                if (p != from && map.BlocksSight(p)) return false;
            }
            return true;
        }

        /// <summary>Bresenham's line algorithm, inclusive of both ends.</summary>
        public static IEnumerable<Pos> Line(Pos a, Pos b)
        {
            int x = a.X, y = a.Y;
            int dx = Math.Abs(b.X - a.X), dy = -Math.Abs(b.Y - a.Y);
            int sx = a.X < b.X ? 1 : -1, sy = a.Y < b.Y ? 1 : -1;
            int err = dx + dy;

            while (true)
            {
                yield return new Pos(x, y);
                if (x == b.X && y == b.Y) yield break;
                int e2 = 2 * err;
                if (e2 >= dy)
                {
                    err += dy;
                    x += sx;
                }
                if (e2 <= dx)
                {
                    err += dx;
                    y += sy;
                }
            }
        }
    }
}
