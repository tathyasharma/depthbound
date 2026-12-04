# Depthbound

A turn-based roguelike dungeon crawler built in **Unity 6 with C#**. Every floor is procedurally generated. Monsters hunt you with A* pathfinding, and you can only see what your torch lights up.

All game rules live in a pure C# model with no Unity dependency. Unity only draws that model and forwards key presses to it. This keeps the game deterministic for a given seed and lets every rule be covered by fast unit tests.

## Controls

| Action | Keys |
|---|---|
| Move / attack (bump into a monster) | Arrow keys or WASD |
| Wait a turn | Space or . |
| Descend stairs | Enter |
| New run after death | R |

## Gameplay

- **Procedural floors:** each depth is a new dungeon of rooms and corridors, with the stairs placed in the room farthest from where you start.
- **Fog of war:** tiles you can currently see are lit, with light falling off toward the edge of your view. Tiles you have explored before stay on the map as a dim memory.
- **Monsters:** rats, goblins, orcs and trolls. Tougher monsters start appearing on deeper floors. A monster sleeps until it sees you, then chases you around obstacles and around other monsters.
- **Progression:** kills give XP. Each level up raises max HP and attack, and every third level also raises defense. Potions heal, and you slowly regenerate HP over time.
- **Score** is based on how deep you got, your kills and your level.

## How to run

1. Install **Unity 6** (6000.0 LTS or newer).
2. In Unity Hub, click **Add, then Add project from disk**, and select this folder.
3. Press **Play** in any scene. The game builds itself at runtime, so there are no scenes, prefabs or art files to set up.

**Running the tests:** go to **Window, then General, then Test Runner, then EditMode, then Run All**. There are 20 tests.

## Architecture

```
Assets/Scripts/Logic   (pure C#, noEngineReferences, unit tested)
  Grid.cs              Pos value type, TileMap (flat array, out of bounds reads as wall), Area
  DungeonGenerator.cs  BSP dungeon generation
  Pathfinder.cs        A* search plus a binary MinHeap
  FieldOfView.cs       ray cast field of view with Bresenham lines
  Game.cs              turn loop, combat, AI, XP, potions, stairs, message log
Assets/Scripts/View    (Unity)
  DungeonView.cs       renders the model with pooled sprites, maps input to actions
  DungeonHud.cs        HP bar, stats, message log, death screen (IMGUI)
  Shapes.cs, Keys.cs   generated sprites, input for both Unity input backends
Assets/Tests/EditMode  generator, pathfinding, field of view and game rule tests
```

### Algorithms

- **BSP dungeon generation.** The map is split recursively along its longer axis until the pieces are close to a minimum size. A room is carved in each leaf, and on the way back up each pair of sibling subtrees is joined by an L-shaped corridor. Because every split gets joined, every room is reachable. A flood-fill test checks this on several seeds.
- **A\* pathfinding.** It runs on a 4-connected grid with a Manhattan heuristic. The heuristic never overestimates the remaining distance, so the paths it finds are shortest paths. Unity's .NET profile has no `PriorityQueue`, so the project uses its own binary heap, with ties broken by insertion order so results are deterministic. Monsters treat other monsters as obstacles, but the goal cell (the player) is always allowed.
- **Field of view.** A Bresenham line is cast from the player to every cell on the edge of a square of the sight radius. Each line stops at the first wall, and the wall itself counts as visible. This costs O(r²) per turn.
- **Turn order.** The player acts, then every monster that is awake acts, then the field of view is recomputed. Moving into a wall does not use up a turn.

### Design decisions

- **Model and view are separate.** `Game` knows nothing about Unity. The view only reads the model's state and calls actions on it (`TryMove`, `Wait`, `TryDescend`). This makes the rules testable and means the same model could also drive a console or web front end.
- **Seeded randomness.** One `System.Random` per run means a bug report can be replayed exactly from its seed.
- **Rendering cost.** The tile sprites are created once and only recoloured when a turn happens. Entity sprites come from a small pool that is reused every turn.

## Ideas for next steps

- Recursive shadowcasting for a more symmetric field of view.
- Items and an inventory, ranged enemies, and a boss floor.
- Smooth movement tweens between turns.
- A save and load system that stores the seed plus the list of actions taken.

## Author

Tathya Sharma, B.Tech CSE, Mahindra University
