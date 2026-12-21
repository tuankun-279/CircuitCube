using System;
using System.Collections.Generic;
using Firebase;
using Firebase.Analytics;
using Firebase.Extensions;
using Studio.Tracking;
using UnityEngine;

namespace CircuitCube.Game
{
    /// <summary>
    /// Firebase Analytics events. Events logged before Firebase is up wait in a short queue. Without a Firebase
    /// config (google-services.json) or in the editor, events only go to the console when <see cref="EchoToConsole"/>
    /// is on, and the game carries on as normal. Consent: Analytics reads the choice the player made in Google's
    /// consent form (UMP writes it in the IAB TCF format that the Analytics SDK reads by itself).
    /// Every event carries the build channel (play, sideload, dev, testlab: <see cref="BuildChannel"/>) so reports
    /// can keep only real players. The user properties build_channel and app_version (<see cref="StartupProperties"/>)
    /// are set before the first event leaves the device, so every event row carries them; app_launch adds the
    /// installer. Closed test and production installs both come from Google Play and cannot be told apart on the
    /// device: separate them by app_version and the production rollout date (docs/analytics/install-channel.md).
    /// No personal data is added.
    /// </summary>
    public static class GameAnalytics
    {
        /// <summary>Print every event to the console (editor and development builds).</summary>
        public static bool EchoToConsole = Application.isEditor;

        const int MaxQueued = 50;
        static readonly List<(string name, Parameter[] args)> Queue = new List<(string, Parameter[])>();
        static readonly Dictionary<string, string> PendingProps = new Dictionary<string, string>();
        static bool _initStarted, _ready, _failed;

        public static void Init()
        {
            if (_initStarted || Application.isEditor) return;   // the editor has no mobile Analytics backend
            _initStarted = true;
            foreach (var p in StartupProperties(BuildChannel.Current, Application.version)) SetUserProperty(p.name, p.value);
            Log("app_launch", ("version", Application.version), ("installer", BuildChannel.Installer.Length > 36 ? BuildChannel.Installer.Substring(0, 36) : BuildChannel.Installer));
            try
            {
                FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
                {
                    if (task.IsFaulted || task.Result != DependencyStatus.Available)
                    {
                        Fail("dependencies " + (task.IsFaulted ? task.Exception?.Message : task.Result.ToString()));
                        return;
                    }
                    try
                    {
                        FirebaseAnalytics.SetAnalyticsCollectionEnabled(true);
                        _ready = true;
                        Drain(PendingProps, Queue, FirebaseAnalytics.SetUserProperty, e => FirebaseAnalytics.LogEvent(e.name, e.args));
                    }
                    catch (Exception e) { Fail(e.Message); }
                });
            }
            catch (Exception e) { Fail(e.Message); }
        }

        /// <summary>Firebase limits: user property names at most 24 characters, values at most 36.</summary>
        public const int MaxPropertyName = 24, MaxPropertyValue = 36;

        /// <summary>
        /// The user properties set at startup, before any event: the build channel and the app version (versionName).
        /// Values are cut to the Firebase limit.
        /// </summary>
        public static (string name, string value)[] StartupProperties(string channel, string version) => new[]
        {
            ("build_channel", Clip(channel)),
            ("app_version", Clip(version)),
        };

        static string Clip(string value)
        {
            if (string.IsNullOrEmpty(value)) return "unknown";
            return value.Length > MaxPropertyValue ? value.Substring(0, MaxPropertyValue) : value;
        }

        /// <summary>
        /// Sends what waited for Firebase: user properties first, then the events in order, so the events logged at
        /// startup already carry the properties. Both collections are emptied.
        /// </summary>
        public static void Drain<T>(Dictionary<string, string> props, List<T> events, Action<string, string> setProperty, Action<T> logEvent)
        {
            foreach (var kv in props) setProperty(kv.Key, kv.Value);
            props.Clear();
            foreach (var e in events) logEvent(e);
            events.Clear();
        }

        static void Fail(string why)
        {
            _failed = true;
            Queue.Clear();
            Debug.LogWarning("[Analytics] off: " + why);
            CrashReports.Problem("analytics", why);
        }

        /// <summary>Log an event. Values may be string, int, long, float, double or bool.</summary>
        public static void Log(string name, params (string key, object value)[] args)
        {
            if (EchoToConsole) Debug.Log("[Analytics] " + name + Describe(args));
            if (_failed || Application.isEditor) return;
            var ps = new Parameter[args.Length + 1];
            for (int i = 0; i < args.Length; i++) ps[i] = ToParameter(args[i].key, args[i].value);
            ps[args.Length] = new Parameter("channel", BuildChannel.Current);
            if (!_ready)
            {
                if (Queue.Count < MaxQueued) Queue.Add((name, ps));
                return;
            }
            try { FirebaseAnalytics.LogEvent(name, ps); }
            catch (Exception e) { Fail(e.Message); }
        }

        /// <summary>A user property (at most 36 characters), kept until Firebase is up.</summary>
        public static void SetUserProperty(string name, string value)
        {
            if (EchoToConsole) Debug.Log("[Analytics] user property " + name + "=" + value);
            if (_failed || Application.isEditor) return;
            if (!_ready) { PendingProps[name] = value; return; }
            try { FirebaseAnalytics.SetUserProperty(name, value); }
            catch (Exception e) { Fail(e.Message); }
        }

        static Parameter ToParameter(string key, object value)
        {
            switch (value)
            {
                case int i: return new Parameter(key, i);
                case long l: return new Parameter(key, l);
                case float f: return new Parameter(key, f);
                case double d: return new Parameter(key, d);
                case bool b: return new Parameter(key, b ? 1L : 0L);
                default: return new Parameter(key, value != null ? value.ToString() : "");
            }
        }

        static string Describe((string key, object value)[] args)
        {
            if (args.Length == 0) return "";
            var sb = new System.Text.StringBuilder(" {");
            for (int i = 0; i < args.Length; i++) sb.Append(i > 0 ? ", " : "").Append(args[i].key).Append('=').Append(args[i].value);
            return sb.Append('}').ToString();
        }
    }
}
