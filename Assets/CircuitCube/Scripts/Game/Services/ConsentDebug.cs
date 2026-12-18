using System.Collections.Generic;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

namespace CircuitCube.Game
{
    /// <summary>
    /// Test Google's consent form (UMP) as a player in the EEA would see it, from Vietnam. Only development builds
    /// (Tools > Circuit Cube > Build > Android Dev APK) set the debug geography; release builds never do, the code is
    /// not even compiled into them. UMP honours the debug geography only on registered test devices: put each phone's
    /// hashed id (UMP prints it in logcat on the first run) on its own line in
    /// Assets/CircuitCube/Resources/UmpTestDevices.txt. That file is gitignored and stays on the PC.
    /// Emulators are test devices without an id. Steps: docs/UMP-EEA-TEST.md.
    /// </summary>
    public static class ConsentDebug
    {
        /// <summary>Resources path of the test device list (one hashed id per line, '#' starts a comment).</summary>
        public const string TestDevicesResource = "UmpTestDevices";

        /// <summary>True only in development player builds: the consent request asks for the EEA form.</summary>
        public static bool On
        {
            get
            {
#if DEVELOPMENT_BUILD && !UNITY_EDITOR
                return true;
#else
                return false;
#endif
            }
        }

        /// <summary>The hashed ids in the file text: trimmed, comments and blank lines skipped, no duplicates.</summary>
        public static List<string> ParseTestDevices(string text)
        {
            var ids = new List<string>();
            if (string.IsNullOrEmpty(text)) return ids;
            foreach (var raw in text.Split('\n'))
            {
                int hash = raw.IndexOf('#');
                string id = (hash >= 0 ? raw.Substring(0, hash) : raw).Trim();
                if (id.Length > 0 && !ids.Contains(id)) ids.Add(id);
            }
            return ids;
        }

        /// <summary>
        /// The debug settings to add to the consent request, or null. Null in every release build: the request then
        /// uses the player's real location.
        /// </summary>
        public static ConsentDebugSettings Settings()
        {
            if (!On) return null;
#if DEVELOPMENT_BUILD && !UNITY_EDITOR
            var file = Resources.Load<TextAsset>(TestDevicesResource);
            var ids = ParseTestDevices(file != null ? file.text : null);
            Debug.Log("[Ads] consent debug: geography EEA, " + ids.Count + " test device id(s)"
                      + (ids.Count == 0 ? " - add this phone's id from logcat to Resources/UmpTestDevices.txt" : ""));
            return new ConsentDebugSettings { DebugGeography = DebugGeography.EEA, TestDeviceHashedIds = ids };
#else
            return null;
#endif
        }
    }
}
