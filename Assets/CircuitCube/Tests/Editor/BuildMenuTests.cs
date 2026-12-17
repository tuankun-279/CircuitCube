using System.IO;
using System.Linq;
using System.Reflection;
using CircuitCube.EditorTools;
using NUnit.Framework;
using UnityEditor;

namespace CircuitCube.Tests
{
    /// <summary>The owner's build menus (2026-12-10): three items, Save-dialog names, -outputPath for headless builds.</summary>
    public class BuildMenuTests
    {
        [Test]
        public void SuggestedName_HasVersionCodeAndKind()
        {
            Assert.AreEqual("CircuitCube-0.1.0-vc4-release.aab", BuildOutput.SuggestedName("CircuitCube", "0.1.0", 4, "aab", "release"));
            Assert.AreEqual("CircuitCube-0.1.0-vc4-release.apk", BuildOutput.SuggestedName("CircuitCube", "0.1.0", 4, ".apk", "release"));
            Assert.AreEqual("CircuitCube-0.1.0-vc4-dev.apk", BuildOutput.SuggestedName("CircuitCube", "0.1.0", 4, "apk", "dev"));
            Assert.AreEqual("CircuitCube-1.2-vc12.apk", BuildOutput.SuggestedName("CircuitCube", "1.2", 12, "apk"));
        }

        [Test]
        public void SuggestedName_MakesUnsafeCharactersSafe()
        {
            Assert.AreEqual("Circuit_Cube-0.1.0-vc4-dev.apk", BuildOutput.SuggestedName("Circuit Cube", "0.1.0", 4, "apk", "dev"));
            Assert.IsFalse(BuildOutput.SuggestedName("A/B", "1:0", 1, "apk").Contains("/"));
        }

        [Test]
        public void OutputPathArg_IsReadInAnyCase()
        {
            var args = new[] { "Unity.exe", "-batchmode", "-OUTPUTPATH", "D:/out/k.aab", "-logFile", "-" };
            Assert.AreEqual("D:/out/k.aab", BuildOutput.Arg(args, BuildOutput.OutputArg));
            Assert.IsNull(BuildOutput.Arg(new[] { "Unity.exe", "-outputPath" }, BuildOutput.OutputArg), "a flag with no value");
            Assert.IsNull(BuildOutput.Arg(new[] { "Unity.exe" }, BuildOutput.OutputArg));
        }

        [Test]
        public void FolderMemory_IsPerProjectAndBuildType()
        {
            Assert.AreEqual("apk-dev", BuildOutput.TypeOf("apk", "dev"));
            Assert.AreNotEqual(BuildOutput.FolderKey("p", BuildOutput.TypeOf("apk", "dev")), BuildOutput.FolderKey("p", BuildOutput.TypeOf("apk", "release")));
            Assert.AreNotEqual(BuildOutput.FolderKey("p", "aab-release"), BuildOutput.FolderKey("q", "aab-release"));
        }

        [Test]
        public void DeleteExtraFolders_RemovesOnlyThisBuildsFolders()
        {
            string root = Path.Combine(Path.GetTempPath(), "circuitcube-build-" + System.Guid.NewGuid().ToString("N"));
            try
            {
                string output = Path.Combine(root, "CircuitCube-0.2.0-vc6-release.aab");
                string backup = Path.Combine(root, "CircuitCube-0.2.0-vc6-release_BackUpThisFolder_ButDontShipItWithYourGame");
                string burst = Path.Combine(root, "Circuit Cube_BurstDebugInformation_DoNotShip");
                string other = Path.Combine(root, "CircuitCube-0.1.0_BackUpThisFolder_ButDontShipItWithYourGame");
                foreach (string d in new[] { backup, burst, other })
                {
                    Directory.CreateDirectory(Path.Combine(d, "sub"));
                    File.WriteAllText(Path.Combine(d, "sub", "a.txt"), "x");
                }
                File.WriteAllText(output, "aab");
                BuildOutput.DeleteExtraFolders(output, "Circuit Cube");
                Assert.IsFalse(Directory.Exists(backup));
                Assert.IsFalse(Directory.Exists(burst));
                Assert.IsTrue(Directory.Exists(other), "another build's folder stays");
                Assert.IsTrue(File.Exists(output), "the build stays");
                Assert.DoesNotThrow(() => BuildOutput.DeleteExtraFolders(output, "Circuit Cube"), "nothing left to delete");
            }
            finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
        }

        [Test]
        public void BuildMenu_HasExactlyTheThreeItems()
        {
            var items = typeof(AndroidBuild).Assembly.GetTypes()
                .SelectMany(t => t.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
                .SelectMany(m => m.GetCustomAttributes<MenuItem>())
                .Select(a => a.menuItem)
                .Where(p => p.StartsWith("Tools/Circuit Cube/Build/"))
                .OrderBy(p => p)
                .ToArray();
            CollectionAssert.AreEquivalent(new[] { AndroidBuild.DevMenu, AndroidBuild.ReleaseApkMenu, AndroidBuild.ReleaseAabMenu }, items);
        }

        [Test]
        public void NextBuild_IsNewerThanTheLastOneOnPlay()
        {
            // the owner raises the version, so only its form is checked
            Assert.IsTrue(System.Version.TryParse(PlayerSettings.bundleVersion, out _), PlayerSettings.bundleVersion);
            Assert.GreaterOrEqual(PlayerSettings.Android.bundleVersionCode, 11, "code 10 (1.5.0) is already on Play");
        }
    }
}
