using CircuitCube.Game;
using NUnit.Framework;
using K = CircuitCube.Game.ShapeTrial.Kind;

namespace CircuitCube.Tests
{
    public class ShapeTrialTests
    {
        [Test]
        public void TrialOpensAfterTenLevelsOfTheShapeBefore()
        {
            Assert.AreEqual(K.NeedLevels, ShapeTrial.StateOf(3, 10, 0, -1));
            Assert.AreEqual(K.NeedLevels, ShapeTrial.StateOf(3, 10, 9, -1));
            Assert.AreEqual(K.Offer, ShapeTrial.StateOf(3, 10, 10, -1));
            Assert.AreEqual(K.Offer, ShapeTrial.StateOf(3, 10, 40, -1));
        }

        [Test]
        public void StartedTrialPlaysThreeLevelsOnce()
        {
            Assert.AreEqual(K.Playing, ShapeTrial.StateOf(3, 10, 10, 0));
            Assert.AreEqual(K.Playing, ShapeTrial.StateOf(3, 10, 10, 2));
            Assert.AreEqual(K.Done, ShapeTrial.StateOf(3, 10, 10, 3));
            Assert.AreEqual(K.Done, ShapeTrial.StateOf(3, 10, 99, 5));   // never offered again
        }

        [Test]
        public void NoTrialLevelsMeansOff()
        {
            Assert.AreEqual(K.None, ShapeTrial.StateOf(0, 10, 50, -1));
        }
    }
}
