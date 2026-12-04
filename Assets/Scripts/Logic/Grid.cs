using System;
using System.Collections.Generic;

namespace Depthbound.Logic
{
    /// <summary>Integer grid position. Immutable value type, safe to use as a dictionary key.</summary>
    public readonly struct Pos : IEquatable<Pos>
    {
        public readonly int X;
        public readonly int Y;

        public Pos(int x, int y)
        {
            X = x;
            Y = y;
        }

        public static readonly Pos Zero = new Pos(0, 0);
        public static readonly Pos Up = new Pos(0, 1);
        public static readonly Pos Down = new Pos(0, -1);
        public static readonly Pos Left = new Pos(-1, 0);
        public static readonly Pos Right = new Pos(1, 0);
        public static readonly Pos[] Cardinal = { Up, Right, Down, Left };

        public static Pos operator +(Pos a, Pos b) => new Pos(a.X + b.X, a.Y + b.Y);
        public static Pos operator -(Pos a, Pos b) => new Pos(a.X - b.X, a.Y - b.Y);
        public static bool operator ==(Pos a, Pos b) => a.X == b.X && a.Y == b.Y;
        public static bool operator !=(Pos a, Pos b) => !(a == b);

        public int Manhattan(Pos other) => Math.Abs(X - other.X) + Math.Abs(Y - other.Y);
        public int DistanceSquared(Pos other) => (X - other.X) * (X - other.X) + (Y - other.Y) * (Y - other.Y);

        public bool Equals(Pos other) => this == other;
        public override bool Equals(object obj) => obj is Pos p && this == p;
        public override int GetHashCode() => (X * 73856093) ^ (Y * 19349663);
        public override string ToString() => "(" + X + ", " + Y + ")";
    }

    public enum Tile : byte
    {
        Wall,
        Floor,
        Stairs
    }

    /// <summary>Axis aligned rectangle of cells, used for BSP areas and rooms.</summary>
    public readonly struct Area
    {
        public readonly int X, Y, W, H;

        public Area(int x, int y, int w, int h)
        {
            X = x;
            Y = y;
            W = w;
            H = h;
        }

        public Pos Center => new Pos(X + W / 2, Y + H / 2);
        public bool Contains(Pos p) => p.X >= X && p.X < X + W && p.Y >= Y && p.Y < Y + H;
    }

    /// <summary>Flat array backed tile grid. Out of bounds reads return Wall so callers never need bounds checks.</summary>
    public class TileMap
    {
        public int Width { get; }
        public int Height { get; }
        readonly Tile[] tiles;

        public TileMap(int width, int height)
        {
            if (width <= 0 || height <= 0) throw new ArgumentOutOfRangeException();
            Width = width;
            Height = height;
            tiles = new Tile[width * height]; // default(Tile) == Wall
        }

        public bool InBounds(Pos p) => p.X >= 0 && p.Y >= 0 && p.X < Width && p.Y < Height;

        public Tile this[Pos p]
        {
            get => InBounds(p) ? tiles[p.Y * Width + p.X] : Tile.Wall;
            set
            {
                if (InBounds(p)) tiles[p.Y * Width + p.X] = value;
            }
        }

        public bool IsWalkable(Pos p) => this[p] != Tile.Wall;
        public bool BlocksSight(Pos p) => this[p] == Tile.Wall;

        public IEnumerable<Pos> AllPositions()
        {
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    yield return new Pos(x, y);
        }
    }
}
