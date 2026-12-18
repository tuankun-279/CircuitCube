using System.Collections.Generic;
using CircuitCube.Game;
using NUnit.Framework;
using Studio.Tracking;

namespace CircuitCube.Tests
{
    /// <summary>1.6.0: analytics rows carry the install channel and version; the UMP debug path stays out of release.</summary>
    public class InstallChannelTests
    {
        [Test]
        public void StartupPropertiesNameChannelAndVersion()
        {
            var props = GameAnalytics.StartupProperties(ChannelRules.Play, "1.6.0");
            CollectionAssert.AreEqual(new[] { ("build_channel", "play"), ("app_version", "1.6.0") }, props);
            foreach (var c in ChannelRules.All)
                Assert.AreEqual(c, GameAnalytics.StartupProperties(c, "1.6.0")[0].value);
        }

        [Test]
        public void StartupPropertiesKeepFirebaseLimits()
        {
            var props = GameAnalytics.StartupProperties(null, new string('9', 80));
            Assert.AreEqual("unknown", props[0].value);
            Assert.AreEqual(GameAnalytics.MaxPropertyValue, props[1].value.Length);
            foreach (var p in GameAnalytics.StartupProperties(ChannelRules.Sideload, "1.6.0"))
            {
                Assert.LessOrEqual(p.name.Length, GameAnalytics.MaxPropertyName, p.name);
                StringAssert.IsMatch("^[a-z][a-z0-9_]*$", p.name);
            }
        }

        [Test]
        public void QueuedPropertiesGoOutBeforeQueuedEvents()
        {
            var props = new Dictionary<string, string> { { "build_channel", "play" }, { "app_version", "1.6.0" } };
            var events = new List<string> { "app_launch", "level_start" };
            var sent = new List<string>();
            GameAnalytics.Drain(props, events, (k, v) => sent.Add("prop:" + k), e => sent.Add("event:" + e));
            CollectionAssert.AreEqual(new[] { "prop:build_channel", "prop:app_version", "event:app_launch", "event:level_start" }, sent);
            Assert.IsEmpty(props);
            Assert.IsEmpty(events);
        }

        [Test]
        public void EditorStartsWithTheEditorChannel()
        {
            Assert.AreEqual(ChannelRules.Editor, GameAnalytics.StartupProperties(BuildChannel.Current, "x")[0].value);
        }

        [Test]
        public void ConsentTestDevicesFileIsParsed()
        {
            var ids = ConsentDebug.ParseTestDevices("# Redmi test phone\r\n  ABC123  \n\nABC123\nDEF456 # second phone\n");
            CollectionAssert.AreEqual(new[] { "ABC123", "DEF456" }, ids);
            Assert.IsEmpty(ConsentDebug.ParseTestDevices(null));
            Assert.IsEmpty(ConsentDebug.ParseTestDevices("# only a comment"));
        }

        [Test]
        public void TheEditorSendsNoConsentDebugSettings()
        {
            Assert.IsFalse(ConsentDebug.On, "the debug geography is compiled only into development player builds");
        }
    }
}
