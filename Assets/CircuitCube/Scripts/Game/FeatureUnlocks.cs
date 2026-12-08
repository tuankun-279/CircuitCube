using UnityEngine;

namespace CircuitCube.Game
{
    /// <summary>
    /// The feature_unlocked event (player-tracking 2.4): sent once per player when a feature the game holds back is
    /// shown for the first time. Circuit Cube holds back two things: a colour mix met after the tutorial
    /// (mix_orange, mix_green; mix_purple only when the tutorial was skipped before its mix level) and the weekly
    /// challenge, whose Home button appears once an unlocked shape is in this week's set. New shapes already send
    /// shape_unlocked and are not repeated here. <c>level</c> is the number of levels the player has won in total.
    /// </summary>
    public static class FeatureUnlocks
    {
        public const string Weekly = "weekly";
        const string PrefsKey = "cc_features_seen";
        const char Sep = ',';

        /// <summary>Feature id of a colour mix ("mix_purple"), or null for a plain colour.</summary>
        public static string MixFeature(int color)
        {
            switch (color)
            {
                case 3: return "mix_purple";   // Red + Blue
                case 5: return "mix_orange";   // Red + Yellow
                case 6: return "mix_green";    // Blue + Yellow
                default: return null;
            }
        }

        /// <summary>The feature is in the comma-separated <paramref name="seen"/> list.</summary>
        public static bool Contains(string seen, string feature)
        {
            if (string.IsNullOrEmpty(seen) || string.IsNullOrEmpty(feature)) return false;
            foreach (var f in seen.Split(Sep)) if (f == feature) return true;
            return false;
        }

        /// <summary>Adds <paramref name="feature"/> to <paramref name="seen"/>; false when it was there already. Pure, for the tests.</summary>
        public static bool Add(ref string seen, string feature)
        {
            if (string.IsNullOrEmpty(feature) || Contains(seen, feature)) return false;
            seen = string.IsNullOrEmpty(seen) ? feature : seen + Sep + feature;
            return true;
        }

        /// <summary>The event's parameters, in order.</summary>
        public static (string key, object value)[] Params(string feature, int level) => new (string, object)[]
        {
            ("feature", feature), ("level", level),
        };

        /// <summary>Records the feature without an event (a player who had it before this build).</summary>
        public static void MarkSeen(string feature)
        {
            string seen = PlayerPrefs.GetString(PrefsKey, "");
            if (Add(ref seen, feature)) PlayerPrefs.SetString(PrefsKey, seen);
        }

        /// <summary>Sends feature_unlocked the first time <paramref name="feature"/> is shown on this device.</summary>
        public static void Unlocked(string feature, int level)
        {
            string seen = PlayerPrefs.GetString(PrefsKey, "");
            if (!Add(ref seen, feature)) return;
            PlayerPrefs.SetString(PrefsKey, seen);
            GameAnalytics.Log("feature_unlocked", Params(feature, level));
        }
    }
}
