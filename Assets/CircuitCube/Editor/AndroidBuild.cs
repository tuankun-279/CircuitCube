using System;
using System.IO;
using CircuitCube.Game;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CircuitCube.EditorTools
{
    /// <summary>
    /// The three Android builds under Tools/Circuit Cube/Build, so a build is one click:
    /// <list type="bullet">
    /// <item><b>Android Dev APK</b>: development build, debug key, Google's test ads. Installs over another debug-signed test build.</item>
    /// <item><b>Android Release APK (phone test)</b>: release build signed with the upload key, real ads as AdsConfig says.</item>
    /// <item><b>Android Release AAB</b>: the file for Play Console.</item>
    /// </list>
    /// Every menu opens a Save dialog with the suggested name CircuitCube-&lt;version&gt;-vc&lt;code&gt;[-dev|-release].&lt;ext&gt;;
    /// the folder is remembered per build type (first time: Builds/Android). Cancel = no build.
    /// Release builds use the keystore and alias in Player Settings > Publishing Settings. The passwords are typed there
    /// (Unity keeps them only until the Editor closes) or come from the environment variables CC_KEYSTORE_PASS and
    /// CC_KEY_PASS. They are never written to a file.
    /// Headless: Unity.exe -batchmode -quit -projectPath &lt;dir&gt; -buildTarget Android
    ///   -executeMethod CircuitCube.EditorTools.AndroidBuild.ReleaseAabBatch -outputPath &lt;file&gt; -logFile &lt;log&gt;
    /// (also DevApkBatch, ReleaseApkBatch). Steps and common errors: docs/BUILD.md.
    /// </summary>
    public static class AndroidBuild
    {
        const string Menu = "Tools/Circuit Cube/Build/";
        const string DefaultFolder = "Builds/Android";
        const string FileStem = "CircuitCube";
        const string KeystorePassEnv = "CC_KEYSTORE_PASS";
        const string KeyPassEnv = "CC_KEY_PASS";

        enum Kind { DevApk, ReleaseApk, ReleaseAab }

        [MenuItem(Menu + "Android Dev APK", priority = 1)]
        static void DevApk() => Interactive(Kind.DevApk);

        [MenuItem(Menu + "Android Release APK (phone test)", priority = 2)]
        static void ReleaseApk() => Interactive(Kind.ReleaseApk);

        [MenuItem(Menu + "Android Release AAB", priority = 3)]
        static void ReleaseAab() => Interactive(Kind.ReleaseAab);

        [MenuItem(Menu + "Open Builds Folder", priority = 20)]
        static void OpenFolder()
        {
            string dir = Path.GetFullPath(EditorPrefs.GetString(PrefKey(Kind.ReleaseAab), DefaultFolder));
            Directory.CreateDirectory(dir);
            EditorUtility.RevealInFinder(dir);
        }

        public static void DevApkBatch() => Batch(Kind.DevApk);
        public static void ReleaseApkBatch() => Batch(Kind.ReleaseApk);
        public static void ReleaseAabBatch() => Batch(Kind.ReleaseAab);

        static void Interactive(Kind kind)
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android
                && !EditorUtility.DisplayDialog("Switch to Android?",
                    "The active platform is " + EditorUserBuildSettings.activeBuildTarget + ". Switch to Android and build?", "Switch", "Cancel"))
                return;

            string folder = EditorPrefs.GetString(PrefKey(kind), DefaultFolder);
            Directory.CreateDirectory(folder);
            string ext = kind == Kind.ReleaseAab ? "aab" : "apk";
            string path = EditorUtility.SaveFilePanel("Save " + Title(kind), folder, SuggestedName(kind), ext);
            if (string.IsNullOrEmpty(path)) return;
            EditorPrefs.SetString(PrefKey(kind), Path.GetDirectoryName(path));

            var result = Run(kind, path, out string message);
            if (result == BuildResult.Succeeded)
            {
                if (EditorUtility.DisplayDialog("Build done", message, "Show file", "OK"))
                    EditorUtility.RevealInFinder(path);
            }
            else EditorUtility.DisplayDialog("Build failed", message, "OK");
        }

        static void Batch(Kind kind)
        {
            string path = ArgAfter("-outputPath");
            if (string.IsNullOrEmpty(path))
                path = Path.Combine(DefaultFolder, SuggestedName(kind) + (kind == Kind.ReleaseAab ? ".aab" : ".apk"));
            var result = Run(kind, path, out string message);
            Debug.Log("[AndroidBuild] " + message);
            EditorApplication.Exit(result == BuildResult.Succeeded ? 0 : 1);
        }

        static BuildResult Run(Kind kind, string path, out string message)
        {
            bool release = kind != Kind.DevApk;
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android
                && !EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
            {
                message = "Could not switch the platform to Android.";
                return BuildResult.Failed;
            }

            string signError = release ? PrepareSigning() : null;
            if (signError != null) { message = signError; return BuildResult.Failed; }

            bool oldCustomKey = PlayerSettings.Android.useCustomKeystore;
            bool oldAab = EditorUserBuildSettings.buildAppBundle;
            var ads = AdsConfig.Load();
            string adsPath = AssetDatabase.GetAssetPath(ads);
            bool oldTestAds = ads.UseTestAds;
            try
            {
                // dev builds: debug key and Google's test ads, whatever the project holds for release
                PlayerSettings.Android.useCustomKeystore = release;
                if (!release && !string.IsNullOrEmpty(adsPath)) { ads.UseTestAds = true; EditorUtility.SetDirty(ads); AssetDatabase.SaveAssets(); }
                EditorUserBuildSettings.buildAppBundle = kind == Kind.ReleaseAab;

                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
                var options = new BuildPlayerOptions
                {
                    scenes = EnabledScenes(),
                    locationPathName = path,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = release ? BuildOptions.None : BuildOptions.Development
                };
                var report = BuildPipeline.BuildPlayer(options);
                var s = report.summary;
                message = s.result == BuildResult.Succeeded
                    ? $"{Title(kind)}: {path}\n{PlayerSettings.bundleVersion} ({PlayerSettings.Android.bundleVersionCode}), {s.totalSize / (1024f * 1024f):0.0} MB, {s.totalTime:mm\\:ss}"
                        + (release && !oldTestAds ? "\nAds: real ad units." : "\nAds: Google's test ads.")
                    : $"{Title(kind)} failed ({s.result}, {s.totalErrors} errors). See the Console.";
                return s.result;
            }
            catch (Exception e)
            {
                message = Title(kind) + " failed: " + e.Message;
                return BuildResult.Failed;
            }
            finally
            {
                PlayerSettings.Android.useCustomKeystore = oldCustomKey;
                EditorUserBuildSettings.buildAppBundle = oldAab;
                if (!release && !string.IsNullOrEmpty(adsPath)) { ads.UseTestAds = oldTestAds; EditorUtility.SetDirty(ads); AssetDatabase.SaveAssets(); }
            }
        }

        // the keystore and alias come from Player Settings; empty passwords are filled from the environment
        static string PrepareSigning()
        {
            string keystore = PlayerSettings.Android.keystoreName;
            if (string.IsNullOrEmpty(keystore) || !File.Exists(keystore))
                return "Upload keystore not found: '" + keystore + "'. Set it in Player Settings > Android > Publishing Settings.";
            if (string.IsNullOrEmpty(PlayerSettings.Android.keyaliasName))
                return "No key alias in Player Settings > Android > Publishing Settings.";
            if (string.IsNullOrEmpty(PlayerSettings.Android.keystorePass))
                PlayerSettings.Android.keystorePass = Environment.GetEnvironmentVariable(KeystorePassEnv) ?? "";
            if (string.IsNullOrEmpty(PlayerSettings.Android.keyaliasPass))
                PlayerSettings.Android.keyaliasPass = Environment.GetEnvironmentVariable(KeyPassEnv) ?? "";
            if (string.IsNullOrEmpty(PlayerSettings.Android.keystorePass) || string.IsNullOrEmpty(PlayerSettings.Android.keyaliasPass))
                return "The keystore passwords are empty. Type both in Player Settings > Android > Publishing Settings "
                    + "(Unity forgets them when the Editor closes), or set " + KeystorePassEnv + " and " + KeyPassEnv + ".";
            return null;
        }

        static string SuggestedName(Kind kind) =>
            $"{FileStem}-{PlayerSettings.bundleVersion}-vc{PlayerSettings.Android.bundleVersionCode}" + (kind == Kind.DevApk ? "-dev" : "-release");

        static string Title(Kind kind) => kind == Kind.DevApk ? "Dev APK" : kind == Kind.ReleaseApk ? "Release APK" : "Release AAB";

        static string PrefKey(Kind kind) => "CircuitCube.AndroidBuild.Folder." + kind;

        static string[] EnabledScenes()
        {
            var list = new System.Collections.Generic.List<string>();
            foreach (var s in EditorBuildSettings.scenes) if (s.enabled) list.Add(s.path);
            return list.ToArray();
        }

        static string ArgAfter(string name)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == name) return args[i + 1];
            return null;
        }
    }
}
