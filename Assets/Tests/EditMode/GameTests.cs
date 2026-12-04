using Depthbound.Logic;
using NUnit.Framework;

namespace Depthbound.Tests
{
    public class GameTests
    {
        static TileMap Corridor() => PathfinderTests.FromRows(
            "############",
            "#..........#",
            "############");

        [Test]
        public void FieldOfView_DoesNotSeeThroughWalls()
        {
            var map = PathfinderTests.FromRows(
                "#########",
                "#...#...#",
                "#########");
            var seen = FieldOfView.Compute(map, new Pos(1, 1), 8);
            Assert.IsTrue(seen.Contains(new Pos(3, 1)));
            Assert.IsTrue(seen.Contains(new Pos(4, 1)), "the wall itself is visible");
            Assert.IsFalse(seen.Contains(new Pos(5, 1)), "nothing behind the wall");
        }

        [Test]
        public void MovingIntoWall_DoesNotSpendTurn()
        {
            var g = new Game(1);
            g.LoadLevel(Corridor(), new Pos(1, 1), new Pos(10, 1));
            int turn = g.Turn;
            Assert.IsFalse(g.TryMove(Pos.Up));
            Assert.AreEqual(turn, g.Turn);
        }

        [Test]
        public void BumpingMonster_Attacks_AndCanKillIt()
        {
            var g = new Game(2);
            g.LoadLevel(Corridor(), new Pos(1, 1), new Pos(10, 1));
            var rat = Game.CreateMonster(EntityKind.Rat, new Pos(2, 1));
            g.Monsters.Add(rat);

            for (int i = 0; i < 10 && !rat.IsDead; i++) g.TryMove(Pos.Right);

            Assert.IsTrue(rat.IsDead);
            Assert.AreEqual(1, g.Kills);
            CollectionAssert.DoesNotContain(g.Monsters, rat);
            Assert.AreEqual(new Pos(1, 1), g.Player.Pos, "attacking does not move the player");
        }

        [Test]
        public void AwakeMonster_ChasesPlayer()
        {
            var g = new Game(3);
            g.LoadLevel(Corridor(), new Pos(1, 1), new Pos(10, 1));
            var goblin = Game.CreateMonster(EntityKind.Goblin, new Pos(7, 1));
            g.Monsters.Add(goblin);

            g.Wait();
            Assert.Less(goblin.Pos.X, 7);
        }

        [Test]
        public void Potion_HealsUpToMax()
        {
            var g = new Game(4);
            g.LoadLevel(Corridor(), new Pos(1, 1), new Pos(10, 1));
            g.Player.Hp = g.Player.MaxHp - 3;
            g.Potions.Add(new Pos(2, 1));
            g.TryMove(Pos.Right);
            Assert.AreEqual(g.Player.MaxHp, g.Player.Hp);
            Assert.IsEmpty(g.Potions);
        }

        [Test]
        public void Descend_OnlyWorksOnStairs_AndIncreasesDepth()
        {
            var g = new Game(5);
            g.LoadLevel(Corridor(), new Pos(1, 1), new Pos(2, 1));
            Assert.IsFalse(g.TryDescend());
            g.TryMove(Pos.Right);
            Assert.IsTrue(g.OnStairs);
            Assert.IsTrue(g.TryDescend());
            Assert.AreEqual(2, g.Depth);
        }

        [Test]
        public void PlayerDeath_EndsGame()
        {
            var g = new Game(6);
            g.LoadLevel(Corridor(), new Pos(1, 1), new Pos(10, 1));
            g.Player.Hp = 1;
            g.Player.Defense = 0;
            g.Monsters.Add(Game.CreateMonster(EntityKind.Troll, new Pos(2, 1)));
            g.Wait();
            Assert.IsTrue(g.IsOver);
            Assert.IsFalse(g.Wait(), "no actions after death");
        }
    }
}
