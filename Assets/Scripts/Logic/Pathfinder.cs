using System;
using System.Collections.Generic;

namespace Depthbound.Logic
{
    /// <summary>
    /// A* search on a 4 connected grid with a Manhattan heuristic (admissible for 4 way movement,
    /// so returned paths are shortest). Uses its own binary heap because Unity's .NET profile
    /// has no PriorityQueue.
    /// </summary>
    public static class Pathfinder
    {
        /// <summary>
        /// Returns the steps from start to goal, excluding start and including goal,
        /// or null if no path exists. The goal is allowed even if <paramref name="isBlocked"/> says
        /// it is occupied (a monster pathing to the player, for example).
        /// </summary>
        public static List<Pos> FindPath(TileMap map, Pos start, Pos goal, Func<Pos, bool> isBlocked = null, int maxExpanded = 5000)
        {
            if (start == goal) return new List<Pos>();
            if (!map.IsWalkable(goal)) return null;

            var open = new MinHeap<Pos>();
            var cameFrom = new Dictionary<Pos, Pos>();
            var cost = new Dictionary<Pos, int> { [start] = 0 };
            var closed = new HashSet<Pos>();

            open.Push(start, start.Manhattan(goal));
            int expanded = 0;

            while (open.Count > 0)
            {
                Pos current = open.Pop();
                if (current == goal) return Rebuild(cameFrom, start, goal);
                if (!closed.Add(current)) continue; // stale heap entry
                if (++expanded > maxExpanded) return null;

                foreach (var dir in Pos.Cardinal)
                {
                    Pos next = current + dir;
                    if (!map.IsWalkable(next) || closed.Contains(next)) continue;
                    if (next != goal && isBlocked != null && isBlocked(next)) continue;

                    int newCost = cost[current] + 1;
                    if (cost.TryGetValue(next, out int old) && newCost >= old) continue;

                    cost[next] = newCost;
                    cameFrom[next] = current;
                    open.Push(next, newCost + next.Manhattan(goal));
                }
            }

            return null;
        }

        static List<Pos> Rebuild(Dictionary<Pos, Pos> cameFrom, Pos start, Pos goal)
        {
            var path = new List<Pos>();
            var p = goal;
            while (p != start)
            {
                path.Add(p);
                p = cameFrom[p];
            }
            path.Reverse();
            return path;
        }
    }

    /// <summary>Binary min-heap keyed by an int priority. Ties are broken by insertion order for determinism.</summary>
    public class MinHeap<T>
    {
        struct Node
        {
            public T Item;
            public int Priority;
            public long Order;
        }

        readonly List<Node> nodes = new List<Node>();
        long counter;

        public int Count => nodes.Count;

        public void Push(T item, int priority)
        {
            nodes.Add(new Node { Item = item, Priority = priority, Order = counter++ });
            int i = nodes.Count - 1;
            while (i > 0)
            {
                int parent = (i - 1) / 2;
                if (!Less(i, parent)) break;
                Swap(i, parent);
                i = parent;
            }
        }

        public T Pop()
        {
            if (nodes.Count == 0) throw new InvalidOperationException("Heap is empty");
            T top = nodes[0].Item;
            int last = nodes.Count - 1;
            nodes[0] = nodes[last];
            nodes.RemoveAt(last);

            int i = 0;
            while (true)
            {
                int l = i * 2 + 1, r = l + 1, smallest = i;
                if (l < nodes.Count && Less(l, smallest)) smallest = l;
                if (r < nodes.Count && Less(r, smallest)) smallest = r;
                if (smallest == i) break;
                Swap(i, smallest);
                i = smallest;
            }
            return top;
        }

        bool Less(int a, int b)
        {
            var x = nodes[a];
            var y = nodes[b];
            return x.Priority < y.Priority || (x.Priority == y.Priority && x.Order < y.Order);
        }

        void Swap(int a, int b)
        {
            var t = nodes[a];
            nodes[a] = nodes[b];
            nodes[b] = t;
        }
    }
}
