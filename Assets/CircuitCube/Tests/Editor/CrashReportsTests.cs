using CircuitCube.Game;
using NUnit.Framework;

namespace CircuitCube.Tests
{
    public class CrashReportsTests
    {
        [Test]
        public void SameProblemIsSentOncePerSession()
        {
            var f = new ReportFilter(30);
            Assert.IsTrue(f.Allow("save_read|IOException|disk full"));
            Assert.IsFalse(f.Allow("save_read|IOException|disk full"));
            Assert.IsTrue(f.Allow("save_read|IOException|other"));
            Assert.AreEqual(2, f.Sent);
        }

        [Test]
        public void AtMostMaxProblemsPerSession()
        {
            var f = new ReportFilter(3);
            for (int i = 0; i < 10; i++) f.Allow("p" + i);
            Assert.AreEqual(3, f.Sent);
            Assert.IsFalse(f.Allow("new one"));
        }

        [Test]
        public void LongAndNullKeysAreSafe()
        {
            var f = new ReportFilter(5);
            Assert.IsTrue(f.Allow(null));
            Assert.IsFalse(f.Allow(""));   // null counts as the empty key
            string a = new string('x', 300) + "a", b = new string('x', 300) + "b";
            Assert.IsTrue(f.Allow(a));
            Assert.IsFalse(f.Allow(b));   // same first 200 characters: same problem
        }
    }
}
