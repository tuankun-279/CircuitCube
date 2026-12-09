using CircuitCube.Game;
using NUnit.Framework;

namespace CircuitCube.Tests
{
    public class HintBankTests
    {
        [Test]
        public void TenExpertsGiveOneHint()
        {
            int bank = 0, credit = 0;
            for (int i = 0; i < 9; i++) Assert.IsFalse(HintBank.AddExpert(ref bank, ref credit, 10, 10));
            Assert.AreEqual(0, bank);
            Assert.AreEqual(9, credit);
            Assert.IsTrue(HintBank.AddExpert(ref bank, ref credit, 10, 10));
            Assert.AreEqual(1, bank);
            Assert.AreEqual(0, credit);
        }

        [Test]
        public void FullBankHoldsTheCreditUntilAHintIsSpent()
        {
            int bank = 10, credit = 0;
            for (int i = 0; i < 25; i++) Assert.IsFalse(HintBank.AddExpert(ref bank, ref credit, 10, 10));
            Assert.AreEqual(10, bank);
            Assert.AreEqual(10, credit);   // stops at one hint's worth
            Assert.IsTrue(HintBank.Spend(ref bank, ref credit, 10, 10));
            Assert.AreEqual(10, bank);     // the held hint fills the gap at once
            Assert.AreEqual(0, credit);
            Assert.IsTrue(HintBank.Spend(ref bank, ref credit, 10, 10));
            Assert.AreEqual(9, bank);
        }

        [Test]
        public void EmptyBankCannotSpend()
        {
            int bank = 0, credit = 5;
            Assert.IsFalse(HintBank.Spend(ref bank, ref credit, 10, 10));
            Assert.AreEqual(0, bank);
            Assert.AreEqual(5, credit);
        }
    }
}
