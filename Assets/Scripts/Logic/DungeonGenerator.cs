using System;
using System.Collections.Generic;

namespace Depthbound.Logic
{
    public class Dungeon
    {
        public TileMap Map;
        public List<Area> Rooms;
        public Pos Start;
        public Pos Stairs;
    }

    /// <summary>
    /// Binary Space Partitioning generator. The map is split recursively into two parts until the
    /// parts are too small, a room is carved in every leaf, and sibling subtrees are joined with an
    /// L shaped corridor on the way back up. Because every split gets joined, every room is reachable.
    /// </summary>
    public class DungeonGenerator
    {
        public const int MinLeafSize = 8;
        const int MinRoomSize = 4;

        readonly Random rng;

        public DungeonGenerator(int seed)
        {
            rng = new Random(seed);
        }

        public Dungeon Generate(int width, int height)
        {
            if (width < MinLeafSize + 2 || height < MinLeafSize + 2)
                throw new ArgumentException("Map too small for BSP generation");

            var map = new TileMap(width, height);
            var rooms = new List<Area>();
            Build(new Area(1, 1, width - 2, height - 2), map, rooms);

            Pos start = rooms[0].Center;

            // Stairs go in the room farthest from the start so each floor has to be crossed.
            Area farthest = rooms[0];
            int best = -1;
            foreach (var room in rooms)
            {
                int d = room.Center.Manhattan(start);
                if (d > best)
                {
                    best = d;
                    farthest = room;
                }
            }

            map[farthest.Center] = Tile.Stairs;
            return new Dungeon { Map = map, Rooms = rooms, Start = start, Stairs = farthest.Center };
        }

        /// <summary>Returns a point inside some room of this subtree, used to connect it to its sibling.</summary>
        Pos Build(Area area, TileMap map, List<Area> rooms)
        {
            bool canSplitHorizontally = area.H >= MinLeafSize * 2;
            bool canSplitVertically = area.W >= MinLeafSize * 2;

            if (!canSplitHorizontally && !canSplitVertically)
                return CarveRoom(area, map, rooms);

            bool vertical;
            if (canSplitVertically && canSplitHorizontally)
                vertical = area.W > area.H || (area.W == area.H && rng.Next(2) == 0);
            else
                vertical = canSplitVertically;

            Pos a, b;
            if (vertical)
            {
                int cut = rng.Next(MinLeafSize, area.W - MinLeafSize + 1);
                a = Build(new Area(area.X, area.Y, cut, area.H), map, rooms);
                b = Build(new Area(area.X + cut, area.Y, area.W - cut, area.H), map, rooms);
            }
            else
            {
                int cut = rng.Next(MinLeafSize, area.H - MinLeafSize + 1);
                a = Build(new Area(area.X, area.Y, area.W, cut), map, rooms);
                b = Build(new Area(area.X, area.Y + cut, area.W, area.H - cut), map, rooms);
            }

            CarveCorridor(map, a, b);
            return rng.Next(2) == 0 ? a : b;
        }

        Pos CarveRoom(Area leaf, TileMap map, List<Area> rooms)
        {
            // Leave at least a one tile wall margin inside the leaf.
            int w = rng.Next(MinRoomSize, leaf.W - 1);
            int h = rng.Next(MinRoomSize, leaf.H - 1);
            int x = leaf.X + rng.Next(1, leaf.W - w);
            int y = leaf.Y + rng.Next(1, leaf.H - h);
            var room = new Area(x, y, w, h);

            for (int ix = room.X; ix < room.X + room.W; ix++)
                for (int iy = room.Y; iy < room.Y + room.H; iy++)
                    map[new Pos(ix, iy)] = Tile.Floor;

            rooms.Add(room);
            return room.Center;
        }

        void CarveCorridor(TileMap map, Pos from, Pos to)
        {
            bool horizontalFirst = rng.Next(2) == 0;
            Pos corner = horizontalFirst ? new Pos(to.X, from.Y) : new Pos(from.X, to.Y);
            CarveLine(map, from, corner);
            CarveLine(map, corner, to);
        }

        static void CarveLine(TileMap map, Pos a, Pos b)
        {
            int dx = Math.Sign(b.X - a.X);
            int dy = Math.Sign(b.Y - a.Y);
            var p = a;
            while (true)
            {
                if (map[p] == Tile.Wall) map[p] = Tile.Floor;
                if (p == b) break;
                p = new Pos(p.X + dx, p.Y + dy);
            }
        }
    }
}
