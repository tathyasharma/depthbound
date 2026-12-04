using Depthbound.Logic;
using NUnit.Framework;

namespace Depthbound.Tests
{
    public class PathfinderTests
    {
        /// <summary>Builds a map from rows of text, top row first. '#' wall, '.' floor.</summary>
        public static TileMap FromRows(params string[] rows)
        {
            int h = rows.Length, w = rows[0].Length;
            var map = new TileMap(w, h);
            for (int row = 0; row < h; row++)
                for (int x = 0; x < w; x++)
                    map[new Pos(x, h - 1 - row)] = rows[row][x] == '#' ? Tile.Wall : Tile.Floor;
            return map;
        }

        [Test]
        public void OpenRoom_PathLengthEqualsManhattanDistance()
        {
            var map = FromRows(
                "#######",
                "#.....#",
                "#.....#",
                "#.....#",
                "#######");
            var path = Pathfinder.FindPath(map, new Pos(1, 1), new Pos(5, 3));
            Assert.IsNotNull(path);
            Assert.AreEqual(6, path.Count);
            Assert.AreEqual(new Pos(5, 3), path[path.Count - 1]);
        }

        [Test]
        public void GoesAroundWalls_WithShortestDetour()
        {
            var map = FromRows(
                "#######",
                "#.....#",
                "#.###.#",
                "#.#.#.#",
                "#.#.#.#",
                "#######");
            // From inside the left column to the right column: must go over the top.
            var path = Pathfinder.FindPath(map, new Pos(1, 1), new Pos(5, 1));
            Assert.IsNotNull(path);
            Assert.AreEqual(3 + 4 + 3, path.Count);
            foreach (var p in path) Assert.IsTrue(map.IsWalkable(p));
        }

        [Test]
        public void ReturnsNull_WhenGoalIsSealedOff()
        {
            var map = FromRows(
                "#####",
                "#.#.#",
                "#####");
            Assert.IsNull(Pathfinder.FindPath(map, new Pos(1, 1), new Pos(3, 1)));
        }

        [Test]
        public void BlockedCells_AreAvoided_ButGoalIsAllowed()
        {
            var map = FromRows(
                "#####",
                "#...#",
                "#...#",
                "#####");
            var blocker = new Pos(2, 1);
            var path = Pathfinder.FindPath(map, new Pos(1, 1), new Pos(3, 1), p => p == blocker || p == new Pos(3, 1));
            Assert.IsNotNull(path);
            CollectionAssert.DoesNotContain(path, blocker);
            Assert.AreEqual(new Pos(3, 1), path[path.Count - 1]);
        }

        [Test]
        public void MinHeap_PopsInPriorityOrder()
        {
            var heap = new MinHeap<string>();
            heap.Push("c", 3);
            heap.Push("a", 1);
            heap.Push("d", 4);
            heap.Push("b", 2);
            Assert.AreEqual("a", heap.Pop());
            Assert.AreEqual("b", heap.Pop());
            Assert.AreEqual("c", heap.Pop());
            Assert.AreEqual("d", heap.Pop());
            Assert.AreEqual(0, heap.Count);
        }
    }
}
