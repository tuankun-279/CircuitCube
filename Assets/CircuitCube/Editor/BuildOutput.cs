using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CircuitCube.EditorTools
{
    /// <summary>
    /// Where a build is written. From a menu: a Save dialog opens with a suggested name such as
    /// <c>Circuit_Cube-1.2.0-vc5.aab</c> in the folder used last time for that type of build (first time: Builds/Android under
    /// the project); the owner can change the name and the folder, and Cancel builds nothing. The folder is remembered
    /// per project and per type (EditorPrefs). Headless (batchmode): <c>-outputPath &lt;file&gt;</c> on the command line,
    /// otherwise the suggested name in Builds/Android.
    /// </summary>
    public static class BuildOutput
    {
        public const string DefaultFolder = "Builds/Android";
        public const string OutputArg = "-outputPath";

        /// <summary>The suggested file name: product-version-vcCode[-suffix].ext, e.g. Circuit_Cube-1.2.0-vc5-dev.apk.</summary>
        public static string SuggestedName(string product, string version, int versionCode, string extension, string suffix = "") =>
            Safe(product) + "-" + Safe(version) + "-vc" + versionCode + (string.IsNullOrEmpty(suffix) ? "" : "-" + Safe(suffix)) + "." + extension.TrimStart('.');

        static string Safe(string s)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
            return s.Replace(' ', '_');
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
        /// The output path for one build, or null when the dialog was cancelled. <paramref name="extension"/> is "aab"
        /// or "apk"; <paramref name="suffix"/> marks the kind (e.g. "dev", "release") and keeps a separate folder memory.
        /// </summary>
        public static string Choose(string extension, string suffix = "")
        {
            string name = SuggestedName(Application.productName, PlayerSettings.bundleVersion, PlayerSettings.Android.bundleVersionCode, extension, suffix);
            if (Application.isBatchMode)
            {
                string fromArgs = Arg(Environment.GetCommandLineArgs(), OutputArg);
                string path = string.IsNullOrEmpty(fromArgs) ? Path.Combine(DefaultFolder, name) : fromArgs;
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
                return path;
            }
            string key = FolderKey(PlayerSettings.productGUID.ToString(), extension + (string.IsNullOrEmpty(suffix) ? "" : "-" + suffix));
            string folder = EditorPrefs.GetString(key, "");
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder)) { Directory.CreateDirectory(DefaultFolder); folder = Path.GetFullPath(DefaultFolder); }
            string chosen = EditorUtility.SaveFilePanel("Save the " + extension.ToUpperInvariant() + " as", folder, name, extension);
            if (string.IsNullOrEmpty(chosen)) { Debug.Log("[BuildOutput] cancelled: nothing was built."); return null; }
            EditorPrefs.SetString(key, Path.GetDirectoryName(chosen));
            return chosen;
        }
    }
}
