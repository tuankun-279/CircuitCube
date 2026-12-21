using System;
using CircuitCube.Core;
using CircuitCube.Game;
using NUnit.Framework;

namespace CircuitCube.Tests
{
    public class FeatureUnlocksTests
    {
        [Test]
        public void MixFeatureNamesEachMixOnly()
        {
            Assert.AreEqual("mix_purple", FeatureUnlocks.MixFeature(Circuit.Red | Circuit.Blue));
            Assert.AreEqual("mix_orange", FeatureUnlocks.MixFeature(Circuit.Red | Circuit.Yellow));
            Assert.AreEqual("mix_green", FeatureUnlocks.MixFeature(Circuit.Blue | Circuit.Yellow));
            Assert.IsNull(FeatureUnlocks.MixFeature(Circuit.Red));
            Assert.IsNull(FeatureUnlocks.MixFeature(Circuit.Blue));
            Assert.IsNull(FeatureUnlocks.MixFeature(Circuit.Yellow));
            Assert.IsNull(FeatureUnlocks.MixFeature(0));
        }

        [Test]
        public void AddRecordsEachFeatureOnce()
        {
            string seen = "";
            Assert.IsTrue(FeatureUnlocks.Add(ref seen, FeatureUnlocks.Weekly));
            Assert.IsFalse(FeatureUnlocks.Add(ref seen, FeatureUnlocks.Weekly), "a second unlock of the same feature");
            Assert.IsTrue(FeatureUnlocks.Add(ref seen, "mix_orange"));
            Assert.AreEqual("weekly,mix_orange", seen);
            Assert.IsTrue(FeatureUnlocks.Contains(seen, "mix_orange"));
            Assert.IsFalse(FeatureUnlocks.Contains(seen, "mix"), "whole ids only, not prefixes");
        }

        [Test]
        public void AddIgnoresEmptyFeature()
        {
            string seen = null;
            Assert.IsFalse(FeatureUnlocks.Add(ref seen, null));
            Assert.IsFalse(FeatureUnlocks.Add(ref seen, ""));
            Assert.IsNull(seen);
        }

        [Test]
        public void ParamsAreFeatureThenLevel()
        {
            var p = FeatureUnlocks.Params("mix_green", 23);
            CollectionAssert.AreEqual(new[] { "feature", "level" }, Array.ConvertAll(p, x => x.key));
            CollectionAssert.AreEqual(new object[] { "mix_green", 23 }, Array.ConvertAll(p, x => x.value));
        }

        [Test]
        public void NamesFitFirebaseLimits()
        {
            foreach (var f in new[] { FeatureUnlocks.Weekly, "mix_purple", "mix_orange", "mix_green", "feature_unlocked" })
            {
                Assert.LessOrEqual(f.Length, 40);
                StringAssert.IsMatch("^[a-z][a-z0-9_]*$", f);
            }
        }
    }
}
