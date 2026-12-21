using CircuitCube.Core;
using NUnit.Framework;

namespace CircuitCube.Tests
{
    /// <summary>The hand-made tutorial level: every tile is where the steps point, it is solvable and short.</summary>
    public class TutorialLevelTests
    {
        [Test]
        public void TheTutorialIsOneLevel()
        {
            Assert.AreEqual(1, TutorialLevels.Count, "1.6.0: the whole tutorial is one level played through");
        }

        [Test]
        public void EveryTileIsOnTheCube()
        {
            foreach (var s in TutorialLevels.SpecOf(1))
                Assert.GreaterOrEqual(TutorialLevels.Find(TutorialLevels.Topology, s.Face, s.Cell), 0, s.Face + s.Cell.ToString());
        }

        [Test]
        public void TheLevelIsSolvedOnlyWhenEveryTileIsTurnedBack()
        {
            var level = TutorialLevels.Build(1);
            Assert.AreEqual(54, level.Tiles.Length);
            Assert.IsTrue(level.IsSolved(true), "solved layout");
            Assert.IsFalse(level.IsSolved(false), "starts unsolved");
            Assert.AreEqual(4, level.Par, "front 1 + side 1 + top corner 2");
            foreach (var t in level.Tiles) t.Rot += Circuit.TapsToSolve(t);
            Assert.IsTrue(level.IsSolved(false), "after the par moves");
        }

        [Test]
        public void EachFaceTeachesItsOwnStep()
        {
            var level = TutorialLevels.Build(1);
            var topo = level.Topo;
            int Turns(char face, int cell) => Circuit.TapsToSolve(level.Tiles[TutorialLevels.Find(topo, face, cell)]);
            Assert.AreEqual(1, Turns('f', 4), "front: the tile to turn");
            Assert.AreEqual(1, Turns('r', 3), "side: the tile that joins red and blue");
            Assert.AreEqual(0, Turns('t', 4), "top: the straight wire is right already (the extra tap to undo)");
            Assert.Greater(Turns('t', 5), 0, "top: the corner is the hint's tile");
            Assert.AreEqual(new[] { Circuit.Blue, Circuit.Red | Circuit.Blue, Circuit.Yellow }, level.Colors, "lamp bar: blue, purple, yellow");
        }
    }
}
