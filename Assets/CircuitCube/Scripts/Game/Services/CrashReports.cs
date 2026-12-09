using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
#if CC_CRASHLYTICS && !UNITY_EDITOR
using Firebase;
using Firebase.Crashlytics;
using Firebase.Extensions;
#endif

namespace CircuitCube.Game
{
    /// <summary>
    /// Firebase Crashlytics: crashes and errors from players' phones show up in the Firebase console (Crashlytics),
    /// with the shape, level, screen and content version as keys.
    /// <list type="bullet">
    /// <item>Crashes and uncaught exceptions: fatal (the Crashlytics SDK catches them itself).</item>
    /// <item><c>Debug.LogError</c> and failed asserts anywhere in the game, and exceptions from tasks nobody awaited:
    /// non-fatal, caught here through the log.</item>
    /// <item>Caught exceptions and failures worth seeing (save, data, cloud, ranks, ads, updates): non-fatal, through
    /// <see cref="Report"/> and <see cref="Problem"/>.</item>
    /// <item>Warnings: breadcrumbs in the Crashlytics log, sent along with the next report of the session.</item>
    /// </list>
    /// Reports made before Firebase is up wait in a short queue. The same problem is sent once per session, and at most
    /// <see cref="MaxPerSession"/> are sent, so an error repeated every frame cannot flood the console.
    /// Built only when the Crashlytics package is in the project (define CC_CRASHLYTICS); in the editor and without the
    /// package it does nothing.
    /// </summary>
    public static class CrashReports
    {
        public const int MaxPerSession = 30;
        const int MaxQueued = 64;

        static bool _started, _ready;
        static string _screen;
        static readonly object Gate = new object();
        static readonly Queue<Item> Pending = new Queue<Item>();
        static readonly ReportFilter Filter = new ReportFilter(MaxPerSession);

        struct Item
        {
            public Exception Error;   // null: a breadcrumb line
            public string Line;
        }

        public static void Init()
        {
            if (_started) return;
            _started = true;
#if CC_CRASHLYTICS && !UNITY_EDITOR
            Application.logMessageReceivedThreaded += OnLog;
            TaskScheduler.UnobservedTaskException += OnUnobservedTask;
            try
            {
                FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
                {
                    if (task.IsFaulted || task.Result != DependencyStatus.Available) { Off(task.IsFaulted ? task.Exception?.Message : task.Result.ToString()); return; }
                    try
                    {
                        Crashlytics.ReportUncaughtExceptionsAsFatal = true;
                        Crashlytics.SetCustomKey("content", GameData.Manifest != null ? GameData.Manifest.contentVersion.ToString() : "0");
                        if (_screen != null) Crashlytics.SetCustomKey("screen", _screen);
                        _ready = true;
                        Flush();
                    }
                    catch (Exception e) { Off(e.Message); }
                });
            }
            catch (Exception e) { Off(e.Message); }
#endif
        }

        /// <summary>Firebase cannot run: stop listening and drop what waits.</summary>
        static void Off(string why)
        {
#if CC_CRASHLYTICS && !UNITY_EDITOR
            Application.logMessageReceivedThreaded -= OnLog;
            TaskScheduler.UnobservedTaskException -= OnUnobservedTask;
#endif
            lock (Gate) Pending.Clear();
            Debug.LogWarning("[Crashlytics] off: " + why);
        }

        /// <summary>Sends what was queued from other threads or before Firebase was up. Call every frame.</summary>
        public static void Tick()
        {
#if CC_CRASHLYTICS && !UNITY_EDITOR
            if (_ready && Pending.Count > 0) Flush();
#endif
        }

        /// <summary>Where the player is, sent with any crash that follows.</summary>
        public static void SetLevel(string shape, int level)
        {
#if CC_CRASHLYTICS && !UNITY_EDITOR
            if (!_ready) return;
            try { Crashlytics.SetCustomKey("shape", shape); Crashlytics.SetCustomKey("level", level.ToString()); }
            catch (Exception) { }
#endif
        }

        /// <summary>The screen being shown (home, shapes, levels, play, result...), sent with any report that follows.</summary>
        public static void SetScreen(string screen)
        {
            _screen = screen;
#if CC_CRASHLYTICS && !UNITY_EDITOR
            if (!_ready) return;
            try { Crashlytics.SetCustomKey("screen", screen); }
            catch (Exception) { }
#endif
        }

        /// <summary>A caught exception worth seeing in the console (non-fatal). <paramref name="where"/> names the part of the game.</summary>
        public static void Report(Exception e, string where = null)
        {
            if (e == null) return;
            Enqueue(new Item { Error = e, Line = where != null ? "[" + where + "] " + e.GetType().Name + ": " + e.Message : null },
                (where ?? "") + "|" + e.GetType().FullName + "|" + e.Message);
        }

        /// <summary>A failure that is not an exception (an SDK error code, a bad file...), sent as a non-fatal.</summary>
        public static void Problem(string where, string message)
        {
            string text = "[" + where + "] " + message;
            Enqueue(new Item { Error = new GameProblem(text, StackHere()), Line = null }, text);
        }

        /// <summary>A line in the Crashlytics log, shown with the next report of this session.</summary>
        public static void Breadcrumb(string line)
        {
#if CC_CRASHLYTICS && !UNITY_EDITOR
            if (string.IsNullOrEmpty(line)) return;
            lock (Gate) { if (Pending.Count < MaxQueued) Pending.Enqueue(new Item { Line = Trim(line, 300) }); }
#endif
        }

        static void Enqueue(Item item, string key)
        {
#if CC_CRASHLYTICS && !UNITY_EDITOR
            lock (Gate)
            {
                if (!Filter.Allow(key)) return;
                if (Pending.Count < MaxQueued) Pending.Enqueue(item);
            }
#endif
        }

#if CC_CRASHLYTICS && !UNITY_EDITOR
        static void Flush()
        {
            while (true)
            {
                Item it;
                lock (Gate)
                {
                    if (Pending.Count == 0) return;
                    it = Pending.Dequeue();
                }
                try
                {
                    if (it.Line != null) Crashlytics.Log(it.Line);
                    if (it.Error != null) Crashlytics.LogException(it.Error);
                }
                catch (Exception) { }
            }
        }

        // runs on any thread: no Unity calls and no logging in here
        static void OnLog(string message, string stack, LogType type)
        {
            switch (type)
            {
                case LogType.Error:
                case LogType.Assert:
                    // exceptions (LogType.Exception) are reported by the Crashlytics SDK itself
                    Enqueue(new Item { Error = new LoggedError(Trim(message, 500), stack) }, "log|" + message);
                    break;
                case LogType.Warning:
                    Breadcrumb("W " + message);
                    break;
            }
        }

        static void OnUnobservedTask(object sender, UnobservedTaskExceptionEventArgs e)
        {
            var ex = e.Exception?.InnerException ?? e.Exception;
            Report(ex, "task");
            e.SetObserved();
        }
#endif

        static string StackHere()
        {
            try { return new System.Diagnostics.StackTrace(2, true).ToString(); }
            catch (Exception) { return null; }
        }

        static string Trim(string s, int max) => s == null || s.Length <= max ? s : s.Substring(0, max);

        /// <summary>A <c>Debug.LogError</c> line, with the stack Unity logged it from.</summary>
        sealed class LoggedError : Exception
        {
            readonly string _stack;
            public LoggedError(string message, string stack) : base(message) { _stack = stack; }
            public override string StackTrace => _stack;
        }

        /// <summary>A failure reported through <see cref="Problem"/>, with the stack of the caller.</summary>
        sealed class GameProblem : Exception
        {
            readonly string _stack;
            public GameProblem(string message, string stack) : base(message) { _stack = stack; }
            public override string StackTrace => _stack;
        }
    }

    /// <summary>Lets each problem through once per session, and at most <c>max</c> in all. Pure, for the tests.</summary>
    public sealed class ReportFilter
    {
        readonly int _max;
        readonly HashSet<string> _seen = new HashSet<string>();

        public ReportFilter(int max) { _max = max; }

        public int Sent => _seen.Count;

        public bool Allow(string key)
        {
            if (_seen.Count >= _max) return false;
            if (key != null && key.Length > 200) key = key.Substring(0, 200);
            return _seen.Add(key ?? "");
        }
    }
}
