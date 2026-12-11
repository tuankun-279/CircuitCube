using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CircuitCube.EditorTools
{
    /// <summary>
    /// Android builds from the menu or headless, ported from the studio template. Every menu opens a Save dialog first
    /// (see <see cref="BuildOutput"/>): the name and folder can be changed, the folder is remembered per build type,
    /// Cancel builds nothing.
    /// <list type="bullet">
    /// <item><c>Tools/Circuit Cube/Build/Android Dev APK</c>: development build, debug signing, Google's test ads,
    /// the F1 debug menu.</item>
    /// <item><c>Tools/Circuit Cube/Build/Android Release APK (phone test)</c>: the release game as an .apk, signed
    /// with the upload key, for <c>adb install -r</c> on a phone that has the Play version.</item>
    /// <item><c>Tools/Circuit Cube/Build/Android Release AAB</c>: the bundle for Play Console.</item>
    /// </list>
    /// Headless: <c>Unity -batchmode -projectPath . -buildTarget Android -executeMethod
    /// CircuitCube.EditorTools.AndroidBuild.ReleaseAabBatch -outputPath Builds/Android/CircuitCube.aab -logFile -</c>
    /// (also <c>ReleaseApkBatch</c> and <c>DevApkBatch</c>).
    /// Scenes: the enabled scenes of File &gt; Build Profiles (EditorBuildSettings).
    /// Signing (release only): when Project Settings &gt; Player &gt; Publishing Settings already has a custom keystore with
    /// its alias and both passwords, that is used and left as it is. Otherwise the keystore path and alias come from
    /// <c>signing.local.json</c> at the project root (gitignored) and the passwords from the environment variables
    /// <c>GAME_KEYSTORE_PASS</c> and <c>GAME_KEY_PASS</c>, set by the owner in his own terminal; those values are cleared
    /// from Player Settings after the build, so they never reach git.
    /// AdMob: the real ad units are in Resources/AdsConfig.asset (they are not secret); development builds always use
    /// Google's test units (<see cref="CircuitCube.Game.AdsConfig.UnitFor"/>). Building is not uploading: the owner
    /// uploads to Play Console.
    /// </summary>
    public static class AndroidBuild
    {
        public const string SigningFile = "signing.local.json";
        public const string StorePassVar = "GAME_KEYSTORE_PASS", KeyPassVar = "GAME_KEY_PASS";
        const string Menu = "Tools/Circuit Cube/Build/";

        [Serializable] sealed class Signing { public string keystore; public string alias; }

        static string[] Scenes()
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0) throw new InvalidOperationException("No enabled scene in File > Build Profiles.");
            return scenes;
        }

        [MenuItem(Menu + "Android Dev APK", priority = 1)]
        public static bool DevApk()
        {
            string output = BuildOutput.Choose("apk", "dev");
            if (output == null) return false;
            bool aab = EditorUserBuildSettings.buildAppBundle, custom = PlayerSettings.Android.useCustomKeystore;
            try
            {
                EditorUserBuildSettings.buildAppBundle = false;
                // debug signing: the project keeps Custom Keystore on for releases, which would ask for the passwords
                PlayerSettings.Android.useCustomKeystore = false;
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = Scenes(),
                    locationPathName = output,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = BuildOptions.Development,
                });
                return Done("dev APK", report);
            }
            finally
            {
                EditorUserBuildSettings.buildAppBundle = aab;
                PlayerSettings.Android.useCustomKeystore = custom;
            }
        }

        [MenuItem(Menu + "Android Release APK (phone test)", priority = 2)]
        public static bool ReleaseApk() => Release(false);

        [MenuItem(Menu + "Android Release AAB", priority = 3)]
        public static bool ReleaseAab() => Release(true);

        static bool Release(bool bundle)
        {
            string kind = bundle ? "release AAB" : "release APK";
            // first the name and folder: Cancel leaves every setting untouched
            string output = bundle ? BuildOutput.Choose("aab") : BuildOutput.Choose("apk", "release");
            if (output == null) return false;
            bool fromEditor = PlayerSettings.Android.useCustomKeystore && File.Exists(PlayerSettings.Android.keystoreName)
                              && !string.IsNullOrEmpty(PlayerSettings.Android.keyaliasName)
                              && !string.IsNullOrEmpty(PlayerSettings.Android.keystorePass) && !string.IsNullOrEmpty(PlayerSettings.Android.keyaliasPass);
            // what Player Settings held before, put back after a build signed from signing.local.json
            bool custom = PlayerSettings.Android.useCustomKeystore;
            string store = PlayerSettings.Android.keystoreName, alias = PlayerSettings.Android.keyaliasName;
            if (!fromEditor)
            {
                if (!File.Exists(SigningFile))
                {
                    Fail("Fill the keystore in Project Settings > Player > Publishing Settings (path, alias and both passwords), or create " + SigningFile + " at the project root.");
                    return false;
                }
                var sig = JsonUtility.FromJson<Signing>(File.ReadAllText(SigningFile));
                string storePass = Environment.GetEnvironmentVariable(StorePassVar);
                string keyPass = Environment.GetEnvironmentVariable(KeyPassVar);
                if (string.IsNullOrEmpty(sig?.keystore) || !File.Exists(sig.keystore)) { Fail("Keystore not found: check \"keystore\" in " + SigningFile + "."); return false; }
                if (string.IsNullOrEmpty(storePass) || string.IsNullOrEmpty(keyPass)) { Fail("Set " + StorePassVar + " and " + KeyPassVar + ", or type both passwords in Project Settings > Player > Publishing Settings."); return false; }
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = sig.keystore;
                PlayerSettings.Android.keyaliasName = sig.alias;
                PlayerSettings.Android.keystorePass = storePass;
                PlayerSettings.Android.keyaliasPass = keyPass;
            }
            Debug.Log("[AndroidBuild] " + kind + " " + PlayerSettings.bundleVersion + " (code " + PlayerSettings.Android.bundleVersionCode + ") signed with alias "
                      + PlayerSettings.Android.keyaliasName + (fromEditor ? " (Player Settings)" : " (" + SigningFile + " and the environment)") + ", output " + Path.GetFullPath(output));
            bool aab = EditorUserBuildSettings.buildAppBundle, dev = EditorUserBuildSettings.development;
            try
            {
                EditorUserBuildSettings.buildAppBundle = bundle;
                EditorUserBuildSettings.development = false;
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = Scenes(),
                    locationPathName = output,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = BuildOptions.None,
                });
                return Done(kind, report);
            }
            finally
            {
                if (!fromEditor)
                {
                    PlayerSettings.Android.keystorePass = "";
                    PlayerSettings.Android.keyaliasPass = "";
                    PlayerSettings.Android.keystoreName = store;
                    PlayerSettings.Android.keyaliasName = alias;
                    PlayerSettings.Android.useCustomKeystore = custom;
                }
                EditorUserBuildSettings.buildAppBundle = aab;
                EditorUserBuildSettings.development = dev;
            }
        }

        static void Fail(string message)
        {
            Debug.LogError("[AndroidBuild] " + message);
            if (!Application.isBatchMode) EditorUtility.DisplayDialog("Build not started", message, "OK");
        }

        static bool Done(string kind, BuildReport report)
        {
            var s = report.summary;
            Debug.Log($"[AndroidBuild] {kind} {s.result}: {s.outputPath}, {s.totalSize / (1024 * 1024)} MB, {s.totalErrors} errors, {s.totalTime}");
            if (s.result == BuildResult.Succeeded && !Application.isBatchMode) EditorUtility.RevealInFinder(s.outputPath);
            return s.result == BuildResult.Succeeded;
        }

        public static void DevApkBatch() => Batch(DevApk);
        public static void ReleaseApkBatch() => Batch(ReleaseApk);
        public static void ReleaseAabBatch() => Batch(ReleaseAab);

        static void Batch(Func<bool> build)
        {
            bool ok = false;
            try { ok = build(); }
            catch (Exception e) { Debug.LogException(e); }
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }
    }
}
