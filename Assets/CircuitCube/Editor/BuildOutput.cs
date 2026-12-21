using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CircuitCube.EditorTools
{
    /// <summary>
    /// Where a build is written. From a menu: a Save dialog opens with a suggested name such as
    /// <c>Circuit_Cube-0.1.0-vc4-release.aab</c> in the folder used last time for that type of build (first time: Builds/Android
    /// under the project); the name and the folder can be changed, and Cancel builds nothing. The folder is remembered
    /// per project and per type of build (EditorPrefs). Headless (batch mode): <c>-outputPath &lt;file&gt;</c> on the command
    /// line, otherwise the suggested name in Builds/Android.
    /// </summary>
    public static class BuildOutput
    {
        public const string DefaultFolder = "Builds/Android";
        public const string OutputArg = "-outputPath";
        public const string Product = "Circuit_Cube";

        /// <summary>The suggested file name: product-version-vcCode[-suffix].ext, e.g. Circuit_Cube-0.1.0-vc4-dev.apk.</summary>
        public static string SuggestedName(string product, string version, int versionCode, string extension, string suffix = "") =>
            Safe(product) + "-" + Safe(version) + "-vc" + versionCode + (string.IsNullOrEmpty(suffix) ? "" : "-" + Safe(suffix)) + "." + extension.TrimStart('.');

        static string Safe(string s, bool spaces = true)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
            return spaces ? s.Replace(' ', '_') : s;
        }

        /// <summary>The value after <paramref name="flag"/> in the command line (any case), or null.</summary>
        public static string Arg(string[] args, string flag)
        {
            for (int i = 0; i < args.Length - 1; i++)
                if (string.Equals(args[i], flag, StringComparison.OrdinalIgnoreCase)) return args[i + 1];
            return null;
        }

        /// <summary>The EditorPrefs key of the last folder for one type of build in this project.</summary>
        public static string FolderKey(string projectId, string type) => "CircuitCube.BuildOutput." + projectId + "." + type;

        /// <summary>
        /// The two folders Unity writes beside a build (IL2CPP sources and Burst debug info). Crash reports do
        /// not need them: the symbols are in the *.symbols.zip beside the build and in the release bundle
        /// (<see cref="AndroidReleaseFixes"/>).
        /// </summary>
        public static string[] ExtraFolders(string outputPath, string productName)
        {
            string full = Path.GetFullPath(outputPath), folder = Path.GetDirectoryName(full);
            return new[]
            {
                Path.Combine(folder, Path.GetFileNameWithoutExtension(full) + "_BackUpThisFolder_ButDontShipItWithYourGame"),
                Path.Combine(folder, Safe(productName, false) + "_BurstDebugInformation_DoNotShip"),
            };
        }

        /// <summary>
        /// Deletes <see cref="ExtraFolders"/> of this build (owner 2026-12-16: no backup folders). Other builds' folders
        /// stay. A folder that cannot be deleted is only a warning: the build itself is fine.
        /// </summary>
        public static void DeleteExtraFolders(string outputPath, string productName)
        {
            foreach (string dir in ExtraFolders(outputPath, productName))
            {
                if (!Directory.Exists(dir)) continue;
                try { Directory.Delete(dir, true); }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                {
                    Debug.LogWarning("[BuildOutput] could not delete " + dir + ": " + e.Message);
                }
            }
        }

        /// <summary>The type of build a folder is remembered for: the extension plus the suffix, e.g. "apk-dev".</summary>
        public static string TypeOf(string extension, string suffix) => extension + (string.IsNullOrEmpty(suffix) ? "" : "-" + suffix);

        /// <summary>
        /// The output path for one build, or null when the dialog was cancelled. <paramref name="extension"/> is "aab" or
        /// "apk"; <paramref name="suffix"/> marks the kind ("dev", "release") and keeps a separate folder memory.
        /// </summary>
        public static string Choose(string extension, string suffix)
        {
            string name = SuggestedName(Product, PlayerSettings.bundleVersion, PlayerSettings.Android.bundleVersionCode, extension, suffix);
            if (Application.isBatchMode)
            {
                string fromArgs = Arg(Environment.GetCommandLineArgs(), OutputArg);
                string path = string.IsNullOrEmpty(fromArgs) ? Path.Combine(DefaultFolder, name) : fromArgs;
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
                return path;
            }
            string key = FolderKey(PlayerSettings.productGUID.ToString(), TypeOf(extension, suffix));
            string folder = EditorPrefs.GetString(key, "");
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder)) { Directory.CreateDirectory(DefaultFolder); folder = Path.GetFullPath(DefaultFolder); }
            string chosen = EditorUtility.SaveFilePanel("Save the " + extension.ToUpperInvariant() + " as", folder, name, extension);
            if (string.IsNullOrEmpty(chosen)) { Debug.Log("[BuildOutput] cancelled: nothing was built."); return null; }
            EditorPrefs.SetString(key, Path.GetDirectoryName(chosen));
            return chosen;
        }
    }
}
