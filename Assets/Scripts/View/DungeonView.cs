using System.Collections.Generic;
using Depthbound.Logic;
using UnityEngine;

namespace Depthbound
{
    /// <summary>
    /// Draws the Game model with sprites and turns key presses into model actions.
    /// The view never changes game state directly, it only calls Game methods and re-renders,
    /// so all rules stay in the tested Logic assembly.
    /// </summary>
    public class DungeonView : MonoBehaviour
    {
        static readonly Color WallLit = new Color(0.42f, 0.36f, 0.3f);
        static readonly Color FloorLit = new Color(0.16f, 0.13f, 0.12f);
        static readonly Color StairsColor = new Color(1f, 0.85f, 0.35f);
        static readonly Color PotionColor = new Color(0.9f, 0.25f, 0.35f);
        static readonly Color PlayerColor = new Color(0.4f, 0.9f, 1f);
        const float RememberedDim = 0.35f;

        public Game Game { get; private set; }

        SpriteRenderer[] tiles;
        readonly List<SpriteRenderer> entityPool = new List<SpriteRenderer>();
        int seed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (FindAnyObjectByType<DungeonView>() != null) return;
            new GameObject("Depthbound").AddComponent<DungeonView>();
        }

        void Awake()
        {
            SetupCamera();
            BuildTiles();
            gameObject.AddComponent<DungeonHud>().View = this;
            NewGame();
        }

        void SetupCamera()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
            }
            cam.orthographic = true;
            // Fit the whole map with room for the HUD above and below.
            cam.orthographicSize = Game.Height * 0.5f + 3f;
            cam.transform.position = new Vector3(Game.Width * 0.5f - 0.5f, Game.Height * 0.5f - 0.5f, -10f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.04f, 0.035f, 0.04f);
        }

        void BuildTiles()
        {
            var root = new GameObject("Tiles").transform;
            root.SetParent(transform, false);
            tiles = new SpriteRenderer[Game.Width * Game.Height];
            var square = Shapes.Square;

            for (int y = 0; y < Game.Height; y++)
            {
                for (int x = 0; x < Game.Width; x++)
                {
                    var go = new GameObject("T");
                    go.transform.SetParent(root, false);
                    go.transform.localPosition = new Vector3(x, y, 0f);
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = square;
                    sr.sortingOrder = 0;
                    tiles[y * Game.Width + x] = sr;
                }
            }
        }

        public void NewGame()
        {
            seed = System.Environment.TickCount;
            Game = new Game(seed);
            Render();
        }

        void Update()
        {
            bool acted = false;

            if (Game.IsOver)
            {
                if (Keys.RestartPressed) NewGame();
                return;
            }

            Pos dir = Keys.DirectionPressed;
            if (dir != Pos.Zero) acted = Game.TryMove(dir);
            else if (Keys.WaitPressed) acted = Game.Wait();
            else if (Keys.DescendPressed) acted = Game.TryDescend();

            if (acted) Render();
        }

        public void Render()
        {
            var g = Game;

            for (int y = 0; y < Game.Height; y++)
            {
                for (int x = 0; x < Game.Width; x++)
                {
                    var p = new Pos(x, y);
                    var sr = tiles[y * Game.Width + x];
                    bool visible = g.Visible.Contains(p);
                    bool remembered = g.Explored.Contains(p);

                    if (!visible && !remembered)
                    {
                        sr.enabled = false;
                        continue;
                    }

                    Color c;
                    switch (g.Map[p])
                    {
                        case Tile.Wall: c = WallLit; break;
                        case Tile.Stairs: c = StairsColor; break;
                        default: c = FloorLit; break;
                    }

                    if (visible)
                    {
                        // Slight falloff with distance sells the torchlight feel.
                        float d = Mathf.Sqrt(p.DistanceSquared(g.Player.Pos)) / Game.SightRadius;
                        c *= Mathf.Lerp(1.15f, 0.7f, d);
                    }
                    else
                    {
                        c = Color.Lerp(Color.black, new Color(c.grayscale, c.grayscale, c.grayscale * 1.2f), RememberedDim);
                    }

                    c.a = 1f;
                    sr.enabled = true;
                    sr.color = c;
                }
            }

            int used = 0;
            foreach (var potion in g.Potions)
                if (g.Visible.Contains(potion))
                    Place(used++, potion, Shapes.Circle, PotionColor, 0.4f);

            foreach (var m in g.Monsters)
                if (g.Visible.Contains(m.Pos))
                    Place(used++, m.Pos, Shapes.Circle, ColorFor(m.Kind), SizeFor(m.Kind));

            if (!g.Player.IsDead)
                Place(used++, g.Player.Pos, Shapes.Diamond, PlayerColor, 0.85f);

            for (int i = used; i < entityPool.Count; i++) entityPool[i].enabled = false;
        }

        void Place(int index, Pos p, Sprite sprite, Color color, float size)
        {
            while (entityPool.Count <= index)
            {
                var go = new GameObject("Entity");
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sortingOrder = 10;
                entityPool.Add(sr);
            }

            var e = entityPool[index];
            e.enabled = true;
            e.sprite = sprite;
            e.color = color;
            e.transform.localPosition = new Vector3(p.X, p.Y, 0f);
            e.transform.localScale = Vector3.one * size;
        }

        public static Color ColorFor(EntityKind kind)
        {
            switch (kind)
            {
                case EntityKind.Rat: return new Color(0.7f, 0.6f, 0.5f);
                case EntityKind.Goblin: return new Color(0.45f, 0.85f, 0.3f);
                case EntityKind.Orc: return new Color(0.95f, 0.45f, 0.2f);
                case EntityKind.Troll: return new Color(0.75f, 0.3f, 0.95f);
                default: return Color.white;
            }
        }

        static float SizeFor(EntityKind kind)
        {
            switch (kind)
            {
                case EntityKind.Rat: return 0.5f;
                case EntityKind.Troll: return 0.95f;
                default: return 0.75f;
            }
        }
    }
}
