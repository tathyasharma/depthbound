using System;
using System.Collections.Generic;

namespace Depthbound.Logic
{
    public enum EntityKind
    {
        Player,
        Rat,
        Goblin,
        Orc,
        Troll
    }

    public class Entity
    {
        public EntityKind Kind;
        public string Name;
        public Pos Pos;
        public int Hp;
        public int MaxHp;
        public int Attack;
        public int Defense;
        public int XpValue;
        public bool Awake;

        public bool IsDead => Hp <= 0;
    }

    /// <summary>
    /// The whole game as a pure model with no Unity dependency. The view only reads this state and
    /// calls the action methods, which keeps every rule testable and the game deterministic per seed.
    /// Turn order: the player acts, then every awake monster acts, then field of view is updated.
    /// </summary>
    public class Game
    {
        public const int Width = 60;
        public const int Height = 34;
        public const int SightRadius = 8;
        public const int PotionHeal = 10;
        const int MaxLogLines = 6;
        const int RegenEveryTurns = 6;

        public int Depth { get; private set; }
        public int Turn { get; private set; }
        public int Kills { get; private set; }
        public int Level { get; private set; } = 1;
        public int Xp { get; private set; }
        public int XpToNextLevel => Level * 10;
        public bool IsOver { get; private set; }

        public TileMap Map { get; private set; }
        public Pos Stairs { get; private set; }
        public Entity Player { get; }
        public List<Entity> Monsters { get; } = new List<Entity>();
        public HashSet<Pos> Potions { get; } = new HashSet<Pos>();
        public HashSet<Pos> Visible { get; private set; } = new HashSet<Pos>();
        public HashSet<Pos> Explored { get; } = new HashSet<Pos>();
        public List<string> Log { get; } = new List<string>();

        public int Score => (Depth - 1) * 500 + Kills * 25 + Level * 100;
        public bool OnStairs => Player.Pos == Stairs;

        readonly Random rng;

        public Game(int seed)
        {
            rng = new Random(seed);
            Player = new Entity { Kind = EntityKind.Player, Name = "you", Hp = 30, MaxHp = 30, Attack = 5, Defense = 1 };
            Descend();
        }

        /// <summary>Used by tests to build a hand made level.</summary>
        public void LoadLevel(TileMap map, Pos playerStart, Pos stairs)
        {
            Map = map;
            Stairs = stairs;
            Map[stairs] = Tile.Stairs;
            Player.Pos = playerStart;
            Monsters.Clear();
            Potions.Clear();
            Explored.Clear();
            UpdateFieldOfView();
        }

        // ---------- Player actions. Each returns true if it used up the turn. ----------

        public bool TryMove(Pos direction)
        {
            if (IsOver) return false;
            Pos target = Player.Pos + direction;

            var monster = MonsterAt(target);
            if (monster != null)
            {
                Attack(Player, monster);
                EndTurn();
                return true;
            }

            if (!Map.IsWalkable(target)) return false;

            Player.Pos = target;
            if (Potions.Remove(target))
            {
                int before = Player.Hp;
                Player.Hp = Math.Min(Player.MaxHp, Player.Hp + PotionHeal);
                Write("You drink a potion (+" + (Player.Hp - before) + " HP).");
            }
            if (OnStairs) Write("Stairs down. Press Enter to descend.");

            EndTurn();
            return true;
        }

        public bool Wait()
        {
            if (IsOver) return false;
            EndTurn();
            return true;
        }

        public bool TryDescend()
        {
            if (IsOver || !OnStairs) return false;
            Descend();
            return true;
        }

        // ---------- Turn resolution ----------

        void EndTurn()
        {
            Turn++;
            if (Turn % RegenEveryTurns == 0 && Player.Hp < Player.MaxHp) Player.Hp++;

            UpdateFieldOfView();
            foreach (var m in Monsters.ToArray())
            {
                if (IsOver) break;
                if (!m.IsDead) MonsterAct(m);
            }
            UpdateFieldOfView();
        }

        void MonsterAct(Entity m)
        {
            if (!m.Awake)
            {
                if (!Visible.Contains(m.Pos)) return;
                m.Awake = true;
                Write("The " + m.Name + " notices you.");
            }

            if (m.Pos.Manhattan(Player.Pos) == 1)
            {
                Attack(m, Player);
                return;
            }

            // Chase with A*, treating other monsters as obstacles so they flow around each other.
            var path = Pathfinder.FindPath(Map, m.Pos, Player.Pos, p => MonsterAt(p) != null, 1500);
            if (path == null || path.Count == 0) return;
            Pos next = path[0];
            if (next != Player.Pos && MonsterAt(next) == null) m.Pos = next;
        }

        void Attack(Entity attacker, Entity defender)
        {
            int damage = Math.Max(1, attacker.Attack - defender.Defense + rng.Next(-1, 2));
            defender.Hp -= damage;

            if (attacker == Player) Write("You hit the " + defender.Name + " for " + damage + ".");
            else Write("The " + attacker.Name + " hits you for " + damage + ".");

            if (!defender.IsDead) return;

            if (defender == Player)
            {
                IsOver = true;
                Write("You died on depth " + Depth + ". Press R to restart.");
                return;
            }

            Monsters.Remove(defender);
            Kills++;
            Write("The " + defender.Name + " dies.");
            GainXp(defender.XpValue);
        }

        void GainXp(int amount)
        {
            Xp += amount;
            while (Xp >= XpToNextLevel)
            {
                Xp -= XpToNextLevel;
                Level++;
                Player.MaxHp += 5;
                Player.Hp = Player.MaxHp;
                Player.Attack += 1;
                if (Level % 3 == 0) Player.Defense += 1;
                Write("You reach level " + Level + "!");
            }
        }

        void UpdateFieldOfView()
        {
            Visible = FieldOfView.Compute(Map, Player.Pos, SightRadius);
            Explored.UnionWith(Visible);
        }

        // ---------- Level setup ----------

        void Descend()
        {
            Depth++;
            var dungeon = new DungeonGenerator(rng.Next()).Generate(Width, Height);
            Map = dungeon.Map;
            Stairs = dungeon.Stairs;
            Player.Pos = dungeon.Start;
            Monsters.Clear();
            Potions.Clear();
            Explored.Clear();

            // Skip the first room so the player never starts next to a monster.
            for (int i = 1; i < dungeon.Rooms.Count; i++)
            {
                var room = dungeon.Rooms[i];
                int count = rng.Next(0, Math.Min(4, 2 + Depth / 2));
                for (int n = 0; n < count; n++)
                {
                    Pos p = RandomFloorIn(room);
                    if (p == Stairs || MonsterAt(p) != null) continue;
                    Monsters.Add(CreateMonster(PickKind(), p));
                }
                if (rng.NextDouble() < 0.35)
                {
                    Pos p = RandomFloorIn(room);
                    if (p != Stairs) Potions.Add(p);
                }
            }

            UpdateFieldOfView();
            Write(Depth == 1 ? "You enter the dungeon. Find the stairs." : "You descend to depth " + Depth + ".");
        }

        Pos RandomFloorIn(Area room) => new Pos(room.X + rng.Next(room.W), room.Y + rng.Next(room.H));

        EntityKind PickKind()
        {
            // Stronger monsters unlock deeper down; weaker ones get rarer.
            var pool = new List<EntityKind> { EntityKind.Rat, EntityKind.Goblin, EntityKind.Goblin };
            if (Depth >= 3) pool.AddRange(new[] { EntityKind.Orc, EntityKind.Orc });
            if (Depth >= 5) pool.Add(EntityKind.Troll);
            if (Depth >= 4) pool.Remove(EntityKind.Rat);
            return pool[rng.Next(pool.Count)];
        }

        public static Entity CreateMonster(EntityKind kind, Pos pos)
        {
            switch (kind)
            {
                case EntityKind.Rat: return Make(kind, "rat", pos, 4, 2, 0, 2);
                case EntityKind.Goblin: return Make(kind, "goblin", pos, 8, 3, 1, 4);
                case EntityKind.Orc: return Make(kind, "orc", pos, 14, 5, 2, 7);
                case EntityKind.Troll: return Make(kind, "troll", pos, 24, 7, 3, 12);
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        static Entity Make(EntityKind kind, string name, Pos pos, int hp, int atk, int def, int xp)
        {
            return new Entity { Kind = kind, Name = name, Pos = pos, Hp = hp, MaxHp = hp, Attack = atk, Defense = def, XpValue = xp };
        }

        public Entity MonsterAt(Pos p)
        {
            foreach (var m in Monsters)
                if (m.Pos == p && !m.IsDead) return m;
            return null;
        }

        void Write(string line)
        {
            Log.Add(line);
            if (Log.Count > MaxLogLines) Log.RemoveAt(0);
        }
    }
}
