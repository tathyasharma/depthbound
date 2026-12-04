using System.Collections.Generic;
using Depthbound.Logic;
using NUnit.Framework;

namespace Depthbound.Tests
{
    public class DungeonGeneratorTests
    {
        [Test]
        public void EveryFloorTile_IsReachableFromStart([Values(1, 2, 3, 42, 1337)] int seed)
        {
            var d = new DungeonGenerator(seed).Generate(60, 34);

            // Flood fill from the start and compare with the total number of walkable tiles.
            var seen = new HashSet<Pos> { d.Start };
            var queue = new Queue<Pos>();
            queue.Enqueue(d.Start);
            while (queue.Count > 0)
            {
                var p = queue.Dequeue();
                foreach (var dir in Pos.Cardinal)
                {
                    var n = p + dir;
                    if (d.Map.IsWalkable(n) && seen.Add(n)) queue.Enqueue(n);
                }
            }

            int walkable = 0;
            foreach (var p in d.Map.AllPositions())
                if (d.Map.IsWalkable(p)) walkable++;

            Assert.AreEqual(walkable, seen.Count);
            Assert.IsTrue(seen.Contains(d.Stairs));
        }

        [Test]
        public void Border_IsAlwaysWall()
        {
            var d = new DungeonGenerator(7).Generate(60, 34);
            for (int x = 0; x < 60; x++)
            {
                Assert.AreEqual(Tile.Wall, d.Map[new Pos(x, 0)]);
                Assert.AreEqual(Tile.Wall, d.Map[new Pos(x, 33)]);
            }
            for (int y = 0; y < 34; y++)
            {
                Assert.AreEqual(Tile.Wall, d.Map[new Pos(0, y)]);
                Assert.AreEqual(Tile.Wall, d.Map[new Pos(59, y)]);
            }
        }

        [Test]
        public void ProducesSeveralRooms_AndStairsAwayFromStart()
        {
            var d = new DungeonGenerator(11).Generate(60, 34);
            Assert.GreaterOrEqual(d.Rooms.Count, 4);
            Assert.AreEqual(Tile.Stairs, d.Map[d.Stairs]);
            Assert.AreNotEqual(d.Start, d.Stairs);
        }

        [Test]
        public void SameSeed_GivesSameMap()
        {
            var a = new DungeonGenerator(99).Generate(60, 34);
            var b = new DungeonGenerator(99).Generate(60, 34);
            foreach (var p in a.Map.AllPositions())
                Assert.AreEqual(a.Map[p], b.Map[p]);
        }
    }
}
