using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CircuitCube.EditorTools
{
    /// <summary>
    /// The three Android builds, the same tooling as KraftForm and Koi Path (the owner runs the build and the upload).
    /// Every menu opens a Save dialog first (see <see cref="BuildOutput"/>): the name and folder can be changed, the
    /// folder is remembered per build type, Cancel builds nothing. Steps and common errors: docs/BUILD.md.
    /// <list type="bullet">
    /// <item><c>Tools/Circuit Cube/Build/Android Dev APK</c>: development build, debug key, Google's test ads, the F1
    /// debug menu.</item>
    /// <item><c>Tools/Circuit Cube/Build/Android Release APK (phone test)</c>: the release game as an .apk, signed with
    /// the upload key, real ad units, for <c>adb install -r</c>.</item>
    /// <item><c>Tools/Circuit Cube/Build/Android Release AAB</c>: the same release as the bundle for Play Console.</item>
    /// </list>
    /// Headless: <c>Unity -batchmode -projectPath . -buildTarget Android -executeMethod
    /// CircuitCube.EditorTools.AndroidBuild.ReleaseAabBatch -outputPath Builds/Android/CircuitCube.aab -logFile -</c>
    /// (also <c>ReleaseApkBatch</c> and <c>DevApkBatch</c>).
    /// Signing (release only): the keystore and alias of Project Settings &gt; Player &gt; Publishing Settings, or else
    /// <c>signing.local.json</c> at the project root (gitignored; see <c>signing.local.example.json</c>). Unity keeps the
    /// passwords only while the Editor is open: type them in Publishing Settings, or set <c>GAME_KEYSTORE_PASS</c> and
    /// <c>GAME_KEY_PASS</c> before Unity starts. What this class fills in from the file or the environment is cleared
    /// after the build, so it never reaches git.
    /// AdMob: the real ad units are in Resources/AdsConfig.asset (they are not secret); development builds always use
    /// Google's test units (<see cref="CircuitCube.Game.AdsConfig.UnitFor"/>).
    /// </summary>
    public static class AndroidBuild
    {
        public const string SigningFile = "signing.local.json";
        public const string ServicesFile = "Assets/google-services.json";
        public const string StorePassVar = "GAME_KEYSTORE_PASS", KeyPassVar = "GAME_KEY_PASS";
        public const string DevMenu = "Tools/Circuit Cube/Build/Android Dev APK";
        public const string ReleaseApkMenu = "Tools/Circuit Cube/Build/Android Release APK (phone test)";
        public const string ReleaseAabMenu = "Tools/Circuit Cube/Build/Android Release AAB";

        [Serializable] sealed class Signing { public string keystore = ""; public string alias = ""; }

        static string[] Scenes()
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0) throw new InvalidOperationException("No enabled scene in File > Build Profiles.");
            return scenes;
        }

        [MenuItem(DevMenu, priority = 1)]
        public static bool DevApk()
        {
            string output = BuildOutput.Choose("apk", "dev");
            if (output == null) return false;
            bool customKey = PlayerSettings.Android.useCustomKeystore;
            try
            {
                PlayerSettings.Android.useCustomKeystore = false;   // debug key: installs over the other dev builds
                EditorUserBuildSettings.buildAppBundle = false;
                EditorUserBuildSettings.development = true;
                return Done("dev APK", Build(output, BuildOptions.Development));
            }
            finally
            {
                PlayerSettings.Android.useCustomKeystore = customKey;
                EditorUserBuildSettings.development = false;
            }
        }

        [MenuItem(ReleaseApkMenu, priority = 2)]
        public static bool ReleaseApk() => Release(false);

        [MenuItem(ReleaseAabMenu, priority = 3)]
        public static bool ReleaseAab() => Release(true);

        static bool Release(bool bundle)
        {
            string kind = bundle ? "release AAB" : "release APK";
            // Firebase: without the file Analytics and Crashlytics would not start in the release
            if (!File.Exists(ServicesFile))
                return Fail(kind, ServicesFile + " is missing. Download it from Firebase > Project settings > Your apps and put it in Assets/.");
            // the name and folder first: Cancel leaves every setting untouched
            string output = bundle ? BuildOutput.Choose("aab", "release") : BuildOutput.Choose("apk", "release");
            if (output == null) return false;

            // what this build fills in, so that only that is cleared afterwards
            bool setPath = false, setStorePass = false, setKeyPass = false;
            bool wasCustom = PlayerSettings.Android.useCustomKeystore;
            string oldStore = PlayerSettings.Android.keystoreName, oldAlias = PlayerSettings.Android.keyaliasName;
            try
            {
                bool editorKey = PlayerSettings.Android.useCustomKeystore && File.Exists(PlayerSettings.Android.keystoreName)
                                 && !string.IsNullOrEmpty(PlayerSettings.Android.keyaliasName);
                if (!editorKey)
                {
                    var sig = File.Exists(SigningFile) ? JsonUtility.FromJson<Signing>(File.ReadAllText(SigningFile)) : null;
                    if (sig == null || string.IsNullOrEmpty(sig.keystore) || !File.Exists(sig.keystore) || string.IsNullOrEmpty(sig.alias))
                        return Fail(kind, "No upload keystore. Choose it in Project Settings > Player > Android > Publishing Settings "
                                          + "(Custom Keystore and the alias), or fill " + SigningFile + " (see signing.local.example.json).", true);
                    PlayerSettings.Android.useCustomKeystore = true;
                    PlayerSettings.Android.keystoreName = sig.keystore;
                    PlayerSettings.Android.keyaliasName = sig.alias;
                    setPath = true;
                }
                if (string.IsNullOrEmpty(PlayerSettings.Android.keystorePass))
                {
                    string v = Environment.GetEnvironmentVariable(StorePassVar);
                    if (!string.IsNullOrEmpty(v)) { PlayerSettings.Android.keystorePass = v; setStorePass = true; }
                }
                if (string.IsNullOrEmpty(PlayerSettings.Android.keyaliasPass))
                {
                    string v = Environment.GetEnvironmentVariable(KeyPassVar);
                    if (!string.IsNullOrEmpty(v)) { PlayerSettings.Android.keyaliasPass = v; setKeyPass = true; }
                }
                if (string.IsNullOrEmpty(PlayerSettings.Android.keystorePass) || string.IsNullOrEmpty(PlayerSettings.Android.keyaliasPass))
                    return Fail(kind, "The keystore passwords are empty (Unity forgets them when the Editor closes). Type the keystore "
                                      + "password and the key password in Project Settings > Player > Android > Publishing Settings, "
                                      + "then build again. Or set " + StorePassVar + " and " + KeyPassVar + " before starting Unity.", true);

                Debug.Log("[AndroidBuild] " + kind + " signed with alias " + PlayerSettings.Android.keyaliasName
                          + (setPath ? " (" + SigningFile + ")" : " (Player Settings)") + ", output " + Path.GetFullPath(output));
                EditorUserBuildSettings.buildAppBundle = bundle;
                EditorUserBuildSettings.development = false;
                return Done(kind, Build(output, BuildOptions.None));
            }
            finally
            {
                // keep the personal path and the passwords out of ProjectSettings (which is in git)
                if (setStorePass) PlayerSettings.Android.keystorePass = "";
                if (setKeyPass) PlayerSettings.Android.keyaliasPass = "";
                if (setPath)
                {
                    PlayerSettings.Android.keystoreName = oldStore;
                    PlayerSettings.Android.keyaliasName = oldAlias;
                    PlayerSettings.Android.useCustomKeystore = wasCustom;
                }
                EditorUserBuildSettings.buildAppBundle = false;
            }
        }

        static BuildReport Build(string output, BuildOptions options) => BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = Scenes(),
            locationPathName = output,
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android,
            options = options,
        });

        static bool Done(string kind, BuildReport report)
        {
            var s = report.summary;
            string line = $"{kind} {s.result}: {s.outputPath}, {s.totalSize / (1024 * 1024)} MB, {s.totalErrors} errors, {s.totalTime}";
            Debug.Log("[AndroidBuild] " + line);
            bool ok = s.result == BuildResult.Succeeded;
            if (ok) BuildOutput.DeleteExtraFolders(s.outputPath, PlayerSettings.productName);
            if (!Application.isBatchMode)
            {
                if (ok) EditorUtility.RevealInFinder(s.outputPath);
                else EditorUtility.DisplayDialog("Circuit Cube build failed", line + "\n\nSee the Console for the first red error. docs/BUILD.md lists the common ones.", "OK");
            }
            return ok;
        }

        /// <summary>A build that cannot start: an error in the Console, a dialog in the Editor (Publishing Settings on request).</summary>
        static bool Fail(string kind, string message, bool offerSettings = false)
        {
            Debug.LogError("[AndroidBuild] " + kind + ": " + message);
            if (Application.isBatchMode) return false;
            if (offerSettings)
            {
                if (EditorUtility.DisplayDialog("Circuit Cube " + kind, message, "Open Publishing Settings", "Close"))
                    SettingsService.OpenProjectSettings("Project/Player");
            }
            else EditorUtility.DisplayDialog("Circuit Cube " + kind, message, "OK");
            return false;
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
