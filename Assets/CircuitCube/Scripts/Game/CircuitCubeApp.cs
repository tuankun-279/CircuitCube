using System.Collections.Generic;
using CircuitCube.Core;
using CircuitCube.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace CircuitCube.Game
{
    /// <summary>
    /// Game flow: Home → Shapes → Levels → Play → Result. The scene (Scenes/CircuitCube.unity) holds the camera, the
    /// event system, the background and the UI prefab; this component only drives them. No UI is created or drawn
    /// here: screens, cards, the Tile prefab and their animations are all assets set up in the editor.
    /// </summary>
    public sealed partial class CircuitCubeApp : MonoBehaviour
    {
        enum State { Home, Shapes, Levels, Playing, Won, Weekly }

        public static int HintsPerLevel => GameData.Rules.hintsPerLevel;
        public static int UndosPerLevel => GameData.Rules.undosPerLevel;

        [Header("Scene")]
        public Camera Cam;
        public UIRoot UI;
        [Header("Board")]
        [Tooltip("Themes/BoardLook.asset, built from the Tile prefabs (Tools/Circuit Cube/Board/Build Board Look).")]
        public BoardLook Look;

        [Header("Look")]
        [Tooltip("Global bloom volume (scene object Bloom, built by Tools/Circuit Cube/Board/Build Bloom). On only in the dark theme: on light backgrounds it washes the board out.")]
        public UnityEngine.Rendering.Volume BloomVolume;
        [Tooltip("Lowest quality level (Edit > Project Settings > Quality, 0 = first) that gets bloom; lower levels keep the sprite glow only.")]
        public int MinBloomQuality = 2;
        [Tooltip("After the box starts to break, how long until the result card slides in (seconds).")]
        public float ResultDelay = 0.3f;
        [Tooltip("Themes/Theme_Dark.asset")] public GameTheme DarkTheme;
        [Tooltip("Themes/Theme_Light.asset")] public GameTheme LightTheme;

        [Header("Level data")]
        [Tooltip("CDN root with manifest.json, groups/, orders/, levels/. Empty = only the data shipped in the build.")]
        public string ContentBaseUrl = "";

        [Header("Camera framing")]
        [Range(0.3f, 1f)] public float PlayScreenShare = 0.72f;
        [Range(0.3f, 1f)] public float HomeScreenShare = 0.55f;

        [Header("Zoom")]
        [Tooltip("How far a pinch (or the mouse wheel) can zoom into the board, against the framed view.")]
        [Range(1.5f, 5f)] public float MaxZoom = 3f;
        [Tooltip("Two taps on empty space within this many seconds zoom back out.")]
        public float DoubleTapTime = 0.32f;

        readonly Tweener _tw = new Tweener();
        State _state;
        int _group;

        CubeLevel _level;
        string _levelCheck = "";   // the level's check from its data file (empty for generated levels)
        CubeBoardView _board;
        int _moves, _hintsLeft, _hintsUsed, _undosLeft, _undosUsed;
        int _adHints;   // hints from a rewarded ad in this level (bank levels only)
        /// <summary>Rotation of every tile when the level started, to count the fewest taps to the finished board.</summary>
        int[] _startRot = new int[0];
        /// <summary>Time spent playing the level: stops while a card or Lumi's note is open, the app is in the background or an ad shows.</summary>
        float _playSeconds;
        int _shownSecond = -1;
        string _statusFmt;
        bool _busy, _cheat;
        System.Action _tipClosed;
        readonly Stack<int> _undo = new Stack<int>();   // tiles the player turned, newest first
        // every tile turned this game in order, sent with an Expert win so the server can play it again (Ranks)
        readonly List<int> _taps = new List<int>();
        bool _tapsWhole = true;   // false when a game saved by an older version resumed without its taps
        bool _shapePropsSet;                           // analytics user properties sent this run
        int _unlockedGroup = -1;                       // a shape the last win unlocked, offered after the result card

        // Input
        bool _pressed, _dragging, _overUi;
        Vector2 _pressPos, _lastPos;
        Vector2 _spin;
        State _reportedState = (State)(-1);   // the screen last sent to Crashlytics
        float _dragThreshold;
        readonly List<RaycastResult> _uiHits = new List<RaycastResult>();
        PointerEventData _ped;

        // Zoom: a narrower field of view plus a sideways camera shift (pan), both on top of the framed view
        float _baseFov, _zoom = 1f;
        Vector2 _pan;                 // camera offset from the framed position, world units in the camera plane
        Vector3 _camFramed;           // camera position FitCamera chose
        bool _pinching, _zoomLogged, _rightPanning;
        float _pinchDist, _lastEmptyTap = -1f;
        Vector2 _pinchMid, _lastEmptyTapPos, _rightLast;

        void Awake()
        {
            Application.targetFrameRate = 60;
            _dragThreshold = Mathf.Max(10f, Screen.dpi > 0 ? Screen.dpi * 0.06f : 10f);
            if (Cam == null) Cam = Camera.main;
            _baseFov = Cam.fieldOfView;
            ApplyTheme(CubeSave.Settings.theme);

            var home = UI.Home;
            home.PlayButton.onClick.AddListener(() =>
            {
                if (NeedsFtue && UI.Tutorial != null)
                {
                    if (CubeSave.TutorialStep <= 0) ShowWelcome();
                    else StartFtueLevel(Mathf.Clamp(CubeSave.TutorialStep, 1, TutorialLevels.Count), false);
                    return;
                }
                StartLevel(CubeSave.CurrentGroup, CubeSave.Unlocked(CubeSave.CurrentGroup));
            });
            home.ShapesButton.onClick.AddListener(ShowShapes);
            home.LevelsButton.onClick.AddListener(() => ShowLevels(CubeSave.CurrentGroup));
            home.SettingsButton.onClick.AddListener(() => OpenSettings(false));
            UI.Shapes.BackButton.onClick.AddListener(Back);
            UI.Levels.BackButton.onClick.AddListener(Back);
            var hud = UI.Hud;
            hud.BackButton.onClick.AddListener(() => { if (_state == State.Playing && !_busy && !CardOpen) OpenSettings(true); });
            hud.RestartButton.onClick.AddListener(() =>
            {
                if (_state != State.Playing || _busy || CardOpen) return;
                if (InFtue) { StartFtueLevel(_ftue, false); return; }
                if (_weeklySlot > 0) { StartWeekly(_group, _weeklySlot); return; }
                if (!InTrial) LogRestart();
                ReplayLevel();
            });
            hud.HintButton.onClick.AddListener(UseHint);
            hud.UndoButton.onClick.AddListener(Undo);
            hud.HelpButton.onClick.AddListener(() => { if (_state == State.Playing && !CardOpen) ShowHowTo(); });
            if (hud.ZoomResetButton != null) hud.ZoomResetButton.onClick.AddListener(() => ResetZoom(true));
            if (hud.ZoomIn != null) hud.ZoomIn.onClick.AddListener(() => { HideZoomTip(); if (CanZoom) ZoomAt(new Vector2(Screen.width, Screen.height) * 0.5f, _zoom * ZoomStep); });
            if (hud.ZoomOut != null) hud.ZoomOut.onClick.AddListener(() => { HideZoomTip(); if (CanZoom) ZoomAt(new Vector2(Screen.width, Screen.height) * 0.5f, _zoom / ZoomStep); });
            if (hud.ZoomFit != null) hud.ZoomFit.onClick.AddListener(() => { HideZoomTip(); if (CanZoom) ResetZoom(true); });

            var r = UI.Result;
            r.Primary.onClick.AddListener(NextLevel);
            r.SecondaryA.onClick.AddListener(() => { if (InFtue) StartFtueLevel(_ftue, false); else ReplayLevel(); });
            r.SecondaryB.onClick.AddListener(ShowHome);
            UI.Tip.Primary.onClick.AddListener(CloseTip);

            var u = UI.Unlock;
            u.Primary.onClick.AddListener(() =>
            {
                int g = _unlockedGroup;
                _unlockedGroup = -1;
                CubeSave.MarkSeenShape(g);   // the card already introduced it
                StartLevel(g, 1);
            });
            u.SecondaryA.onClick.AddListener(() => { _unlockedGroup = -1; NextLevel(); });

            var st = UI.Settings;
            st.Close.onClick.AddListener(CloseSettings);
            st.Resume.onClick.AddListener(CloseSettings);
            st.Restart.onClick.AddListener(() => { CloseSettings(); AppReview.Quit(); if (InFtue) StartFtueLevel(_ftue, false); else if (_weeklySlot > 0) StartWeekly(_group, _weeklySlot); else { if (!InTrial) LogRestart(); ReplayLevel(); } });
            st.Home.onClick.AddListener(() => { CloseSettings(); AppReview.Quit(); SaveInProgress(); ShowHome(); });
            st.ThemePicked += SetTheme;
            st.ZoomButtonsChanged += UpdateZoomPanel;
            if (st.Privacy != null) st.Privacy.onClick.AddListener(() => RewardedAds.ShowPrivacyOptions());
            WireTutorial();
            WireRanks();
        }

        void Start()
        {
            CrashReports.Init();   // first, so errors while the rest starts are reported
            GameAnalytics.Init();
            SendLeftoverQuit();
            RewardedAds.Init();
            Loc.Changed += OnLanguageChanged;
            CloudSave.Init();
            Ranks.Init();
            CubeSave.Merged += OnCloudMerged;
            HideAll();
            UI.Splash.Show();
            UI.Splash.SetProgress(0f);
            UI.Splash.Status.text = Loc.T("Loading levels...") + "  ·  v" + Application.version;
            GameData.Reload();
            // the bar gives the logo a moment on screen; Home waits a little longer for a new publish to come in
            _splashUntil = Time.realtimeSinceStartup + SplashWaitSeconds;
            _contentReady = string.IsNullOrEmpty(ContentBaseUrl);
            _tw.Run(0.9f, p => UI.Splash.SetProgress(Tweener.Ease(p)), () => _splashShown = true);
            AppUpdates.Downloaded += OfferUpdateRestart;
            if (!string.IsNullOrEmpty(ContentBaseUrl)) SyncContent(true);
            else AppUpdates.Check(GameData.Rules.updateBelow);
        }

        void OnApplicationPause(bool paused)
        {
            if (!paused) { ResumeAttempt(); return; }
            HoldQuit();
            SaveInProgress();
            SaveWeeklyClock();
            CloudSave.Flush();
            AppUpdates.OnPause();
        }

        bool _restartOffered;

        /// <summary>A downloaded update: offer the restart on a menu screen (never in the middle of a level).</summary>
        void OfferUpdateRestart()
        {
            if (_restartOffered || !AppUpdates.ReadyToInstall || CardOpen || _state == State.Playing || _state == State.Won) return;
            _restartOffered = true;
            ShowTip(Loc.T("Update ready"), Loc.T("A new version of Circuit Cube has been downloaded. Restart now to finish updating; your progress is kept."),
                Loc.T("Restart now"), AppUpdates.Complete);
        }

        // the player may switch the phone between light and dark while the game is in the background
        void OnApplicationFocus(bool focus)
        {
            if (focus) AppUpdates.OnResume();
            // back in front after a while: look for a new publish soon
            if (focus && _syncedOnce) _nextSync = Mathf.Min(_nextSync, Time.realtimeSinceStartup + 2f);
            if (focus && CubeSave.Settings != null && CubeSave.Settings.theme == "system" && Themes.Current != null && Themes.IsDark != SystemTheme.IsDark())
                SetTheme("system");
        }
        void OnApplicationQuit()
        {
            SaveInProgress();
            SaveWeeklyClock();
            QuitAttempt();
            PlayerPrefs.DeleteKey(PendingQuitKey);
        }

        // ---------------- Level analytics ----------------

        /// <summary>The attempt at the level in play, for level_quit (only real levels: no tutorial, no debug cheats).</summary>
        readonly LevelAttempt _attempt = new LevelAttempt();
        const string PendingQuitKey = "cc_pending_quit";

        static int ContentVersion => GameData.Manifest != null ? GameData.Manifest.contentVersion : 0;

        /// <summary>shape, level, serial, rev and cv of the level in play, then <paramref name="extra"/>.</summary>
        (string key, object value)[] LevelParams(params (string key, object value)[] extra)
        {
            int n = _level.Number;
            var p = new (string key, object value)[5 + extra.Length];
            p[0] = ("shape", GameData.Group(_group).id);
            p[1] = ("level", n);
            p[2] = ("serial", GameData.SerialAt(_group, n));
            p[3] = ("rev", GameData.RevAt(_group, n));
            p[4] = ("cv", ContentVersion);
            System.Array.Copy(extra, 0, p, 5, extra.Length);
            return p;
        }

        void LogRestart()
        {
            _attempt.Close();   // a restart is logged as level_restart, not level_quit
            GameAnalytics.Log("level_restart", LevelParams(("moves", _moves)));
        }

        /// <summary>The player leaves the level in play (menu, another level, the app closing): send level_quit once.</summary>
        void QuitAttempt()
        {
            var q = _state == State.Playing ? _attempt.Quit(_moves, _hintsUsed, _undosUsed, _playSeconds) : null;
            _attempt.Close();
            if (q != null) GameAnalytics.Log("level_quit", q.Params());
        }

        /// <summary>Going to the background: keep the quit on disk, in case the app is killed there.</summary>
        void HoldQuit()
        {
            var q = _state == State.Playing ? _attempt.Peek(_moves, _hintsUsed, _undosUsed, _playSeconds) : null;
            if (q == null) { PlayerPrefs.DeleteKey(PendingQuitKey); return; }
            q.pausedAt = System.DateTime.UtcNow.Ticks;
            PlayerPrefs.SetString(PendingQuitKey, JsonUtility.ToJson(q));
            PlayerPrefs.Save();
        }

        /// <summary>Back from the background: a pause over a minute ends the attempt with the quit kept when it left.</summary>
        void ResumeAttempt()
        {
            var q = TakePendingQuit();
            if (q == null) return;
            // no attempt open: the quit is left over from a run killed in the background (Unity also calls this at launch)
            if (_attempt.Open)
            {
                if (!LevelAttempt.PausedTooLong(q.pausedAt, System.DateTime.UtcNow)) return;   // a short break: keep playing
                _attempt.Close();
            }
            GameAnalytics.Log("level_quit", q.Params());
        }

        /// <summary>A quit kept by the last run, which was killed in the background: send it now.</summary>
        void SendLeftoverQuit()
        {
            var q = TakePendingQuit();
            if (q != null) GameAnalytics.Log("level_quit", q.Params());
        }

        static LevelQuit TakePendingQuit()
        {
            string json = PlayerPrefs.GetString(PendingQuitKey, "");
            if (json.Length == 0) return null;
            PlayerPrefs.DeleteKey(PendingQuitKey);
            try { return JsonUtility.FromJson<LevelQuit>(json); }
            catch (System.Exception) { return null; }
        }

        /// <summary>Remember the board of the level being played, so it continues where it stopped.</summary>
        void SaveInProgress()
        {
            if (_state != State.Playing || _level == null || _cheat || InFtue || _weeklySlot > 0) return;
            int serial = GameData.SerialAt(_group, _level.Number);
            if (serial <= 0) return;
            var ip = new InProgress { serial = serial, position = _level.Number, check = _levelCheck, moves = _moves, hintsUsed = _hintsUsed, adHints = _adHints, undosUsed = _undosUsed, seconds = _playSeconds, taps = _tapsWhole ? new List<int>(_taps) : new List<int>() };
            var sb = new System.Text.StringBuilder(_level.Tiles.Length);
            for (int i = 0; i < _level.Tiles.Length; i++)
            {
                var t = _level.Tiles[i];
                sb.Append((char)('0' + ((t.Rot % t.Ports) + t.Ports) % t.Ports));
                if (t.Locked) ip.hintedTiles.Add(i);
            }
            ip.rotations = sb.ToString();
            CubeSave.SetInProgress(_group, ip);
        }

        void RestoreInProgress()
        {
            int serial = GameData.SerialAt(_group, _level.Number);
            var ip = CubeSave.GetInProgress(_group);
            if (serial <= 0 || ip == null || ip.serial != serial || ip.rotations == null || ip.rotations.Length != _level.Tiles.Length) return;
            // the level was edited in a publish since: its old rotations would scramble the new board
            if (!string.IsNullOrEmpty(ip.check) && ip.check != _levelCheck) return;
            for (int i = 0; i < _level.Tiles.Length; i++) _level.Tiles[i].Rot = ip.rotations[i] - '0';
            foreach (int i in ip.hintedTiles) if (i >= 0 && i < _level.Tiles.Length) _level.Tiles[i].Locked = true;
            _moves = ip.moves;
            _playSeconds = ip.seconds;
            _taps.Clear();
            if (ip.taps != null && ip.taps.Count == ip.moves) _taps.AddRange(ip.taps);
            else _tapsWhole = false;
            _hintsUsed = ip.hintsUsed;
            _hintsLeft = Mathf.Max(0, HintsPerLevel - _hintsUsed);
            _adHints = ip.adHints;
            _undosUsed = ip.undosUsed;
            _undosLeft = Mathf.Max(0, UndosPerLevel - _undosUsed);
        }

        // ---------------- Screens ----------------

        void HideAll()
        {
            SaveWeeklyClock();   // whatever screen comes next, the time played so far is kept
            UI.Splash.Hide(); UI.Home.Hide(); UI.Shapes.Hide(); UI.Levels.Hide(); UI.Hud.Hide();
            if (UI.Weekly != null) UI.Weekly.Hide();
            CloseCards();
        }

        void CloseCards()
        {
            UI.Result.gameObject.SetActive(false);
            UI.Tip.gameObject.SetActive(false);
            UI.Unlock.gameObject.SetActive(false);
            UI.Settings.gameObject.SetActive(false);
            if (UI.Boards != null) UI.Boards.gameObject.SetActive(false);
            if (UI.WeeklyResult != null) UI.WeeklyResult.gameObject.SetActive(false);
            if (UI.NameSheet != null) UI.NameSheet.gameObject.SetActive(false);
            if (UI.Report != null) UI.Report.gameObject.SetActive(false);
            UI.Dim.SetActive(false);
            ResetCardRise();
            if (UI.Fx != null) UI.Fx.HideAll();
            if (UI.FlyingStars != null) foreach (var st in UI.FlyingStars) if (st != null) st.gameObject.SetActive(false);
            _starsInFlight = 0;
        }

        bool CardOpen => UI.Result.gameObject.activeSelf || UI.Tip.gameObject.activeSelf
                         || UI.Unlock.gameObject.activeSelf || UI.Settings.gameObject.activeSelf
                         || (UI.Boards != null && UI.Boards.gameObject.activeSelf) || (UI.WeeklyResult != null && UI.WeeklyResult.gameObject.activeSelf)
                         || (UI.NameSheet != null && UI.NameSheet.gameObject.activeSelf)
                         || (UI.Report != null && UI.Report.gameObject.activeSelf);

        void OpenSettings(bool paused)
        {
            GameAudio.Play(Sfx.PanelOpen);
            UI.Dim.SetActive(true);
            UI.Settings.Open(paused);
            FillSettingsName();
        }

        void CloseSettings()
        {
            if (UI.Settings.gameObject.activeSelf) GameAudio.Play(Sfx.PanelClose);
            UI.Settings.gameObject.SetActive(false);
            if (!UI.Result.gameObject.activeSelf && !UI.Tip.gameObject.activeSelf) UI.Dim.SetActive(false);
        }

        /// <summary>The shape icon of a group in the current theme (from the ShapeCard prefab's icon lists).</summary>
        Sprite GroupIcon(int g)
        {
            var info = GameData.Group(g);
            return UI.Shapes.CardPrefab.IconFor(string.IsNullOrEmpty(info.icon) ? info.id : info.icon);
        }

        void ShowHome()
        {
            QuitAttempt();
            _ftue = 0;
            ClearNotes();
            _state = State.Home;
            _busy = false;
            GameAudio.Music(MusicTrack.Menu);
            _tw.Clear();
            HideAll();
            if (AppUpdates.ReadyToInstall && !_restartOffered) _tw.Run(0.6f, p => { }, OfferUpdateRestart);   // after the screen settles
            int g = CubeSave.CurrentGroup;
            // A solved decorative shape of the current group spins behind the title. It is not a real level.
            int lg = Mathf.Max(0, System.Array.IndexOf(LevelPlan.GroupIds, GameData.GroupId(g)));
            var topo = LevelPlan.TopologyFor(lg, lg == 0 ? 4 : 1);
            var demo = CubeGenerator.Generate(0, topo, new[] { 1, 2, 4 }, 424242u, 0);
            foreach (var t in demo.Tiles) t.Rot = 0;
            SetBoard(demo, false, HomeScreenShare);
            _board.transform.rotation = StartRotation(topo, -24f, 35f);
            _spin = new Vector2(14f, 0f);

            var h = UI.Home;
            h.Show();
            SlideIn(h);
            var info = GameData.Group(g);
            int total = Mathf.Max(1, info.levelCount);
            int next = CubeSave.Unlocked(g);
            h.PlayLabel.text = Loc.T("Play");
            h.GroupLabel.text = Loc.T(info.name);
            h.StarsLabel.text = LevelScore.WholeStarText(CubeSave.TotalStarHalves);
            h.GroupName.text = Loc.T(info.name);
            h.GroupProgress.text = info.endless ? Loc.F("Level {0}", next) : Loc.F("Level {0} / {1}", Mathf.Min(next, total), total);
            h.GroupFill.anchorMax = new Vector2(info.endless ? 1f : Mathf.Clamp01(CubeSave.Beaten(g) / (float)total), h.GroupFill.anchorMax.y);
            var icon = GroupIcon(g);
            if (icon != null) h.GroupIcon.sprite = icon;
            bool anyNew = ShapeTrial.Waiting();   // a shape trial to take or finish also lights the dot
            for (int i = 0; i < GameData.GroupCount; i++) anyNew |= CubeSave.HasNewLevels(i);
            if (h.ShapesBadge != null) h.ShapesBadge.SetActive(anyNew);
            FillHomeRanks();
            if (!_shapePropsSet) { _shapePropsSet = true; SetShapeProperties(); }
        }

        void ShowShapes()
        {
            QuitAttempt();
            _state = State.Shapes;
            HideAll();
            GameAudio.Music(MusicTrack.Menu);
            var s = UI.Shapes;
            s.Show();
            SlideIn(s);
            int starHalves = CubeSave.TotalStarHalves;
            s.StarsLabel.text = LevelScore.WholeStarText(starHalves);
            int next = 0;
            for (int g = 0; g < GameData.GroupCount; g++)
            {
                var info = GameData.Group(g);
                int group = g;
                bool open = CubeSave.GroupOpen(g);
                var rule = GameData.Unlock(g);
                int pre = GameData.IndexOf(rule.group);
                string hint = UnlockHint(rule, pre, starHalves);
                int total = Mathf.Max(1, info.levelCount);
                var card = Slot(s.List, s.CardPrefab, ref next);
                string iconId = string.IsNullOrEmpty(info.icon) ? info.id : info.icon;
                if (card.IconFor(iconId) != null) card.Set(iconId, Loc.T(info.name), Loc.T(info.blurb), open, info.endless ? CubeSave.Beaten(g) : Mathf.Min(CubeSave.Beaten(g), total),
                    total, info.endless, hint, () => ShowLevels(group));
                else card.Set(IconIndex(g), Loc.T(info.name), Loc.T(info.blurb), open, info.endless ? CubeSave.Beaten(g) : Mathf.Min(CubeSave.Beaten(g), total),
                    total, info.endless, hint, () => ShowLevels(group));
                card.SetNew(CubeSave.HasNewLevels(g));
                SetTrialCard(card, g);
            }
            HideRest(s.List, next);
        }

        /// <summary>
        /// The next child of a list to fill, reusing the ones made for an earlier screen before making a new copy, so
        /// opening a screen again does not rebuild it. <paramref name="skip"/> is a template child to leave alone.
        /// </summary>
        static T Slot<T>(Transform parent, T prefab, ref int next, Transform skip = null) where T : Component
        {
            while (next < parent.childCount)
            {
                var c = parent.GetChild(next++);
                if (c == skip) continue;
                c.gameObject.SetActive(true);
                return c.GetComponent<T>();
            }
            var made = Instantiate(prefab, parent);
            made.gameObject.SetActive(true);
            next = parent.childCount;
            return made;
        }

        /// <summary>Hide the list children left over after <paramref name="next"/>.</summary>
        static void HideRest(Transform parent, int next, Transform skip = null)
        {
            for (int i = next; i < parent.childCount; i++)
            {
                var c = parent.GetChild(i);
                if (c != skip) c.gameObject.SetActive(false);
            }
        }

        /// <summary>Card art is in generator group order; data groups pick theirs by id.</summary>
        static int IconIndex(int g)
        {
            int i = System.Array.IndexOf(LevelPlan.GroupIds, GameData.Group(g).icon);
            if (i < 0) i = System.Array.IndexOf(LevelPlan.GroupIds, GameData.GroupId(g));
            return Mathf.Max(0, i);
        }

        static int TotalBeaten()
        {
            int n = 0;
            for (int g = 0; g < GameData.GroupCount; g++) n += CubeSave.Beaten(g);
            return n;
        }

        /// <summary>
        /// Analytics user properties for comparing shapes: how many are open and the one with the most levels beaten
        /// (the player's main shape). Set at start and after each win.
        /// </summary>
        static void SetShapeProperties()
        {
            int open = 0, best = -1, bestBeaten = 0;
            for (int g = 0; g < GameData.GroupCount; g++)
            {
                if (CubeSave.GroupOpen(g)) open++;
                int b = CubeSave.Beaten(g);
                if (b > bestBeaten) { bestBeaten = b; best = g; }
            }
            GameAnalytics.SetUserProperty("shapes_open", open.ToString());
            GameAnalytics.SetUserProperty("main_shape", best >= 0 ? GameData.GroupId(best) : "none");
        }

        /// <summary>
        /// What a locked shape card asks for: stars collected out of the stars needed, and the level rule. Counts are
        /// whole stars, half stars left out (29½ shows as 29 / 30), matching the rule, which needs the full 30.
        /// </summary>
        static string UnlockHint(UnlockRule rule, int pre, int starHalves)
        {
            if (rule.IsNone) return "";
            string levels = pre >= 0 && rule.cleared > 0 ? Loc.F("Beat level {0} of {1}", rule.cleared, Loc.T(GameData.Group(pre).name)) : "";
            if (rule.stars <= 0) return levels;
            string stars = Loc.F("Collect {0} stars ({1} / {0})", rule.stars, Mathf.Min(starHalves / 2, rule.stars));
            if (rule.groupStars > 0 && pre >= 0)
                stars += "\n" + Loc.F("{0} of them in {1} ({2} / {0})", rule.groupStars, Loc.T(GameData.Group(pre).name),
                    Mathf.Min(CubeSave.GroupStarHalves(pre) / 2, rule.groupStars));
            if (levels.Length == 0) return stars;
            return stars + "\n" + Loc.F("or beat level {0} of {1}", rule.cleared, Loc.T(GameData.Group(pre).name));
        }

        void ShowLevels(int group)
        {
            var from = _state;
            QuitAttempt();
            _state = State.Levels;
            _group = group;
            HideAll();
            GameAudio.Music(MusicTrack.Menu);
            CubeSave.MarkLevelsSeen(group);
            var lv = UI.Levels;
            lv.Show();
            SlideIn(lv);
            var info = GameData.Group(group);
            lv.Title.text = Loc.T(info.name);
            int unlocked = CubeSave.Unlocked(group);
            int total = Mathf.Max(1, info.levelCount);
            lv.Subtitle.text = Loc.T(info.blurb);   // hidden in the V2 layout; kept for older prefabs
            lv.StarsLabel.text = LevelScore.WholeStarText(CubeSave.TotalStarHalves);
            int beaten = CubeSave.Beaten(group), groupHalves = 0;
            for (int l = 1; l <= beaten; l++) groupHalves += LevelScore.HalfStars(CubeSave.Points(group, l));
            lv.ProgressValue.text = (info.endless ? beaten.ToString() : Mathf.Min(beaten, total) + " / " + total) + "  ·  " + LevelScore.WholeStarText(groupHalves) + " " + Loc.T(groupHalves / 2 == 1 ? "star" : "stars");
            lv.ProgressFill.anchorMax = new Vector2(info.endless ? 1f : Mathf.Clamp01(beaten / (float)total), lv.ProgressFill.anchorMax.y);
            // which shape players pick: "shapes" = chosen on the Shapes screen, "won"/"play" = back from a level
            GameAnalytics.Log("shape_open", ("shape", info.id), ("beaten", beaten), ("stars_total", CubeSave.TotalStarHalves / 2),
                ("from", from == State.Shapes ? "shapes" : from == State.Won ? "won" : from == State.Playing ? "play" : "other"));
            int next = 0;
            int count = info.endless ? Mathf.Max(total, ((unlocked + 11) / 4 + 1) * 4) : total;
            for (int l = 1; l <= count; l++)
            {
                int level = l;
                var node = Slot(lv.Grid, lv.NodePrefab, ref next);
                node.Set(l, l <= unlocked, CubeSave.Points(group, l), () => StartLevel(group, level), l == unlocked);
            }
            HideRest(lv.Grid, next);
            // Scroll so the next level to play is in view.
            Canvas.ForceUpdateCanvases();
            if (lv.Scroll != null)
                lv.Scroll.verticalNormalizedPosition = 1f - Mathf.Clamp01((unlocked - 8) / (float)Mathf.Max(1, count - 8));
        }

        void Back()
        {
            if (UI.Settings.gameObject.activeSelf) { if (!UI.Settings.CloseLanguageSheet()) CloseSettings(); return; }
            if (UI.Tip.gameObject.activeSelf) { CloseTip(); return; }
            if (UI.Report != null && UI.Report.gameObject.activeSelf) { CloseReport(); return; }
            if (UI.NameSheet != null && UI.NameSheet.gameObject.activeSelf) { CloseNameSheet(); return; }
            if (UI.Boards != null && UI.Boards.gameObject.activeSelf) { CloseBoards(); return; }
            if (UI.WeeklyResult != null && UI.WeeklyResult.gameObject.activeSelf) { ShowWeekly(_weekGroup); return; }
            switch (_state)
            {
                case State.Weekly: ShowHome(); break;
                case State.Playing: if (!_busy) OpenSettings(true); break;
                case State.Won: if (_weeklySlot > 0) ShowWeekly(_weekGroup); else if (InTrial) ShowShapes(); else ShowLevels(_group); break;
                case State.Levels: ShowShapes(); break;
                case State.Shapes: ShowHome(); break;
                default: Application.Quit(); break;
            }
        }

        void NextLevel()
        {
            if (InFtue) { CloseCards(); ClearNotes(); FtueNext(); return; }
            if (InTrial) { TrialNext(); return; }
            if (_unlockedGroup >= 0)
            {
                // offer the new shape first; "Later" comes back here with the offer cleared
                UI.Result.gameObject.SetActive(false);
                var u = UI.Unlock;
                var ng = GameData.Group(_unlockedGroup);
                u.Caption.text = Loc.T("NEW SHAPE UNLOCKED");
                u.Title.text = Loc.T(ng.name);
                u.Body.text = Loc.T(ng.blurb);
                var icon = GroupIcon(_unlockedGroup);
                if (icon != null) u.Art.sprite = icon;
                UI.Dim.SetActive(true);
                GameAudio.Play(Sfx.Unlock);
                u.Open();
                return;
            }
            var info = GameData.Group(_group);
            if (!info.endless && _level.Number >= info.levelCount)
            {
                for (int g = 0; g < GameData.GroupCount; g++)
                    if (g != _group && CubeSave.GroupOpen(g) && CubeSave.Beaten(g) < GameData.LevelCount(g)) { StartLevel(g, CubeSave.Unlocked(g)); return; }
                ShowShapes();
                return;
            }
            StartLevel(_group, _level.Number + 1);
        }

        void StartLevel(int group, int number) => StartLevel(group, number, false);

        /// <param name="cheat">Debug menu: play any level of any group without unlocking it first.</param>
        /// <param name="trial">A shape trial level (ShapeTrial): played like a cheat level (nothing saved), its own analytics.</param>
        void StartLevel(int group, int number, bool cheat, bool trial = false)
        {
            QuitAttempt();
            _trialGroup = trial ? group : -1;
            int max = GameData.MaxLevel(group);
            if (cheat) number = Mathf.Clamp(number, 1, max);
            else
            {
                if (!CubeSave.GroupOpen(group)) group = 0;
                number = Mathf.Clamp(Mathf.Min(number, CubeSave.Unlocked(group)), 1, max);
            }
            _group = group;
            if (!trial) CubeSave.CurrentGroup = group;   // a trial keeps Home on the player's own shape
            _tw.Clear();
            _ftue = 0;
            _weeklySlot = 0;
            SetHelpButtons(true);
            var level = GameData.Build(group, number);
            if (level == null)
            {
                // Past the levels downloaded to this device and no connection to fetch more.
                ShowLevels(group);
                if (RemoteContent.NeedsUpdate) ShowUpdateTip();
                else ShowTip(Loc.T("More levels need the internet"),
                    Loc.T("Levels arrive ten at a time. Connect to the internet and open the game again to unlock the next ones."), Loc.T("OK"), null);
                return;
            }
            _cheat = cheat;
            _level = level;
            CaptureStart();
            _moves = 0;
            _hintsUsed = 0;
            _hintsLeft = HintsPerLevel;
            _adHints = 0;
            _undosUsed = 0;
            _undosLeft = UndosPerLevel;
            _undo.Clear();
            _unlockedGroup = -1;
            _shownMoves = _shownLit = _shownTotal = _shownHints = _shownUndos = _shownSecond = -1;
            var data = GameData.LevelDataAt(group, number);
            _levelCheck = data != null ? data.check ?? "" : "";
            if (!cheat) RestoreInProgress();
            CrashReports.SetLevel(GameData.Group(group).id, number);
            _zoomLogged = false;
            if (!trial) GameAnalytics.Log("level_start", LevelParams(("resumed", _moves > 0)));
            if (!cheat) _attempt.Begin(GameData.Group(group).id, number, GameData.SerialAt(group, number), GameData.RevAt(group, number), ContentVersion);
            _busy = false;
            _state = State.Playing;
            HideAll();
            GameAudio.Music(MusicTrack.Play);
            SetBoard(_level, true, PlayScreenShare);
            _board.transform.rotation = StartRotation(_level.Topo, -28f, 38f);
            _spin = Vector2.zero;

            var hud = UI.Hud;
            hud.Show();
            hud.Title.text = HudTitle();
            hud.Tip.text = (group == 0 && number <= 3) || !CubeSave.SeenHowTo ? Loc.T("Drag to turn the shape  ·  Tap a tile to rotate it") : "";
            // the first levels with mixed colours spell the mixes out
            string mixes = CubeSave.MixWins < MixFormulaWins ? MixFormula(_level.Colors) : null;
            if (mixes != null && hud.LampTray == null) hud.Tip.text = mixes;   // the lamp tray shows the mix itself
            ResetMascot();
            if (hud.Mascot != null) hud.Mascot.Say(Mascot.Mood.Idle, null);
            if (hud.LampTray != null) SetupLampTray();
            else
            {
            int chips = 0;
            var seen = new HashSet<int>();
            foreach (int c in _level.Colors)
            {
                if (!seen.Add(c)) continue;
                Slot(hud.Legend, hud.ChipPrefab, ref chips).Set(CubeColors.Energy(c), CubeColors.EnergyName(c));
            }
            HideRest(hud.Legend, chips);
            // one dot per lamp, copied from the template dot in the prefab
            var template = hud.DotTemplate.transform;
            hud.DotTemplate.gameObject.SetActive(false);
            int dots = 0;
            for (int i = 0; i < _board.TotalLamps; i++) Slot(hud.LampDots, hud.DotTemplate, ref dots, template);
            HideRest(hud.LampDots, dots, template);
            }
            UpdateHud();
            UpdateZoomPanel();
            StartLesson(group, number, cheat);

            if (!CubeSave.SeenShape(group))
            {
                var info = GameData.Group(group);
                ShowTip(Loc.F("New shape: {0}", Loc.T(info.name)), Loc.T(info.blurb) + "\n\n" + Loc.T("The rules are the same: turn tiles until every lamp gets exactly its colour."), Loc.T("Let's go"),
                    () => CubeSave.MarkSeenShape(group));
            }
            else if (!CubeSave.SeenMix && MixFormula(_level.Colors) != null)   // only without the tutorial layer: the Mix lesson shows this
            {
                ShowTip(Loc.T("Colours mix!"),
                    Loc.T("When two power sources share one wire, their colours combine.\n\nRed + Blue = Purple\nRed + Yellow = Orange\nBlue + Yellow = Green\n\nA lamp lights only when it gets exactly its colour."),
                    Loc.T("Got it"), () => CubeSave.SeenMix = true);
            }
            else if (_contentNotice) ShowContentNotice();   // a publish came in during the last level
        }

        /// <summary>Won levels with mixed colours after which the HUD stops spelling the mixes out.</summary>
        const int MixFormulaWins = 10;

        static int TotalWins()
        {
            int n = 0;
            for (int g = 0; g < GameData.GroupCount; g++) n += CubeSave.Beaten(g);
            return n;
        }

        /// <summary>Settings switched the language: menus redraw, the HUD rewrites its lines.</summary>
        void OnLanguageChanged()
        {
            _shownMoves = _shownLit = _shownTotal = _shownHints = _shownUndos = _shownSecond = -1;
            if (_level != null && (_state == State.Playing || _state == State.Won))
                UI.Hud.Title.text = HudTitle();
            if (InMenus) DebugRefresh();
        }

        // ---------------- Live content ----------------

        /// <summary>Seconds between looks for a new publish while the game is open.</summary>
        const float SyncEverySeconds = 180f;
        /// <summary>Longest the splash waits for a new publish (the player's own levels) before showing Home.</summary>
        const float SplashWaitSeconds = 3.5f;

        float _nextSync = float.MaxValue, _splashUntil;
        bool _splashShown, _contentReady, _syncedOnce, _contentNotice;

        /// <summary>
        /// Download a new publish in the background. Whatever level is being played stays as it is (it is already in
        /// memory); menus show the new data at once, and a player in a level hears about it when the level is over.
        /// </summary>
        void SyncContent(bool first)
        {
            if (RemoteContent.Busy || string.IsNullOrEmpty(ContentBaseUrl)) return;
            _nextSync = Time.realtimeSinceStartup + SyncEverySeconds;
            StartCoroutine(RemoteContent.Sync(ContentBaseUrl, CubeSave.Beaten, () =>
            {
                _syncedOnce = true;
                _contentReady = true;
                _nextSync = Time.realtimeSinceStartup + SyncEverySeconds;
                if (first) AppUpdates.Check(GameData.Rules.updateBelow);   // with the rules just downloaded
                if (RemoteContent.LastChanged && !first) _contentNotice = true;
                if (InMenus) DebugRefresh();
                if (RemoteContent.NeedsUpdate && !CardOpen && InMenus) ShowUpdateTip();
            }, () =>
            {
                // new level counts and group names show at once, before the levels themselves download
                if (InMenus) DebugRefresh();
            }, CubeSave.CurrentGroup, () => _contentReady = true));
        }

        bool InMenus => !UI.Splash.gameObject.activeSelf && (_state == State.Home || _state == State.Shapes || _state == State.Levels || _state == State.Weekly);

        /// <summary>Called every frame: leave the splash, look for a publish, tell the player about one.</summary>
        void TickContent()
        {
            float now = Time.realtimeSinceStartup;
            if (UI.Splash.gameObject.activeSelf && _splashShown && (_contentReady || now >= _splashUntil))
            {
                if (NeedsFtue && CubeSave.TutorialStep <= 0 && UI.Tutorial != null) ShowWelcome();
                else ShowHome();
            }
            if (now >= _nextSync) SyncContent(false);
            if (_contentNotice && InMenus && !CardOpen) ShowContentNotice();
        }

        void ShowContentNotice()
        {
            _contentNotice = false;
            GameAnalytics.Log("content_notice", ("version", GameData.Manifest != null ? GameData.Manifest.contentVersion : 0));
            ShowTip(Loc.T("New levels are here"), Loc.T("Fresh levels just arrived while you were playing. Your progress and stars are kept."), Loc.T("Nice"), null);
        }

        void ShowUpdateTip() => ShowTip(Loc.T("Update to play more"),
            Loc.T("New levels are out, and they need the latest version of Circuit Cube. Update the game to play them."), Loc.T("Update"),
            () => AppUpdates.Check(int.MaxValue));   // any newer version is a must here: the full-screen Play update

        void ShowTip(string title, string body, string button, System.Action onClose)
        {
            var t = UI.Tip;
            t.Title.text = title;
            t.Body.text = body;
            t.PrimaryLabel.text = button;
            _tipClosed = onClose;
            UI.Dim.SetActive(true);
            GameAudio.Play(Sfx.PanelOpen);
            t.Open();
        }

        void CloseTip()
        {
            if (UI.Tip.gameObject.activeSelf) GameAudio.Play(Sfx.PanelClose);
            UI.Tip.gameObject.SetActive(false);
            if (!UI.Result.gameObject.activeSelf) UI.Dim.SetActive(false);
            var cb = _tipClosed; _tipClosed = null;
            cb?.Invoke();
        }

        /// <summary>A first view that shows three sides. A tetrahedron is turned so one corner points at the camera.</summary>
        static Quaternion StartRotation(BoardTopology topo, float pitch, float yaw)
        {
            if (topo.Count > 0 && topo.Cells[0].Ports == 3)
                return Quaternion.Euler(-12f, 0f, 0f) * Quaternion.FromToRotation(new Vector3(1f, 1f, 1f).normalized, Vector3.back);
            return Quaternion.Euler(pitch, yaw, 0f);
        }

        void SetBoard(CubeLevel level, bool interactive, float share)
        {
            if (_board != null) Destroy(_board.gameObject);
            var go = new GameObject("Board");
            _board = go.AddComponent<CubeBoardView>();
            _board.Build(level, Look, Cam, interactive);
            FitCamera(_board.Radius, share, interactive);
        }

        float _fitRadius, _fitShare;
        bool _fitPlaying;
        Vector2Int _fitScreen;

        /// <summary>Frame the board again when the screen changes (rotation, a foldable opening, the editor's Game view).</summary>
        void RefitOnResize()
        {
            var size = new Vector2Int(Screen.width, Screen.height);
            if (size == _fitScreen || _board == null || _fitRadius <= 0f) return;
            FitCamera(_fitRadius, _fitShare, _fitPlaying);
        }

        void FitCamera(float radius, float share, bool playing)
        {
            _fitRadius = radius; _fitShare = share; _fitPlaying = playing;
            _fitScreen = new Vector2Int(Screen.width, Screen.height);
            // Keep the whole shape in view however it is turned, with room for the HUD above and below.
            float r = radius + (playing ? 0.2f : 0f);
            float vHalf = _baseFov * 0.5f * Mathf.Deg2Rad;
            float hHalf = Mathf.Atan(Mathf.Tan(vHalf) * Mathf.Max(0.3f, Cam.aspect));
            float fit = Mathf.Min(Mathf.Atan(Mathf.Tan(vHalf) * share), hHalf * 0.96f);
            float dist = r / Mathf.Sin(fit);
            float lift = playing ? 0.03f : 0.01f;
            _camFramed = new Vector3(0, lift * dist, -dist);
            Cam.transform.rotation = Quaternion.identity;
            _tw.Stop(Cam);
            _zoom = 1f;
            _pan = Vector2.zero;
            ApplyZoom();
        }

        // ---------------- Zoom ----------------

        /// <summary>Field of view and camera shift from <see cref="_zoom"/> and <see cref="_pan"/>.</summary>
        void ApplyZoom()
        {
            Cam.fieldOfView = 2f * Mathf.Atan(Mathf.Tan(_baseFov * 0.5f * Mathf.Deg2Rad) / _zoom) * Mathf.Rad2Deg;
            // the zoomed view may move at most as far as the board reaches past the narrower frame
            float reach = _fitRadius * (1f - 1f / _zoom) * 1.15f;
            _pan = Vector2.ClampMagnitude(_pan, reach);
            Cam.transform.position = _camFramed + new Vector3(_pan.x, _pan.y, 0f);
            var reset = UI.Hud.ZoomResetButton;
            bool buttons = UI.Hud.ZoomPanel != null && UI.Hud.ZoomPanel.activeSelf;   // the pill has its own fit button
            if (reset != null && reset.gameObject.activeSelf != (_zoom > 1.02f && !buttons)) reset.gameObject.SetActive(_zoom > 1.02f && !buttons);
            if (buttons) ShowZoomLevel();
            if (!_zoomLogged && _zoom > 1.25f && _state == State.Playing && _level != null && _weeklySlot == 0)   // weekly runs log weekly_* only
            {
                _zoomLogged = true;
                GameAnalytics.Log("zoom_used", ("shape", GameData.Group(_group).id), ("level", _level.Number));
            }
        }

        /// <summary>Each press of the zoom buttons zooms in or out by this much.</summary>
        const float ZoomStep = 1.4f;
        int _shownZoom = -1;

        /// <summary>The zoom pill on emulators (or when Settings turns it on), with a tip the first time.</summary>
        void UpdateZoomPanel()
        {
            var hud = UI.Hud;
            if (hud.ZoomPanel == null) return;
            bool on = Emulator.ZoomButtonsOn && _state == State.Playing;
            hud.ZoomPanel.SetActive(on);
            bool tip = on && (CubeSave.Tips & CubeSave.TipZoom) == 0;
            if (hud.ZoomTip != null) hud.ZoomTip.SetActive(tip);
            if (tip)
            {
                CubeSave.Tips |= CubeSave.TipZoom;
                _tw.Run(ZoomTipSeconds, p => { }, HideZoomTip, hud.ZoomTip);
            }
            _shownZoom = -1;
            ApplyZoom();
        }

        const float ZoomTipSeconds = 6f;

        void HideZoomTip() { if (UI.Hud.ZoomTip != null) UI.Hud.ZoomTip.SetActive(false); }

        void ShowZoomLevel()
        {
            var hud = UI.Hud;
            int tenths = Mathf.RoundToInt(_zoom * 10f);
            if (tenths == _shownZoom) return;
            _shownZoom = tenths;
            if (hud.ZoomLevel != null) hud.ZoomLevel.text = (tenths / 10) + "." + (tenths % 10) + "x";
            if (hud.ZoomIn != null) hud.ZoomIn.interactable = _zoom < MaxZoom - 0.01f;
            if (hud.ZoomOut != null) hud.ZoomOut.interactable = _zoom > 1.01f;
            if (hud.ZoomFit != null) hud.ZoomFit.interactable = _zoom > 1.01f;
        }

        /// <summary>World units per screen pixel in the plane through the board's centre.</summary>
        float WorldPerPixel => 2f * -_camFramed.z * Mathf.Tan(Cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Max(1, Screen.height);

        /// <summary>Zoom to <paramref name="zoom"/> keeping the board point under <paramref name="screen"/> where it is.</summary>
        void ZoomAt(Vector2 screen, float zoom)
        {
            zoom = Mathf.Clamp(zoom, 1f, MaxZoom);
            if (Mathf.Approximately(zoom, _zoom)) return;
            _tw.Stop(Cam);
            Vector2 fromCentre = screen - new Vector2(Screen.width, Screen.height) * 0.5f;
            Vector2 before = fromCentre * WorldPerPixel;
            _zoom = zoom;
            Cam.fieldOfView = 2f * Mathf.Atan(Mathf.Tan(_baseFov * 0.5f * Mathf.Deg2Rad) / _zoom) * Mathf.Rad2Deg;
            Vector2 after = fromCentre * WorldPerPixel;
            _pan += before - after;
            ApplyZoom();
        }

        /// <summary>Move the zoomed view with the fingers (the board follows them).</summary>
        void PanPixels(Vector2 delta)
        {
            if (_zoom <= 1.001f) return;
            _pan -= delta * WorldPerPixel;
            ApplyZoom();
        }

        /// <summary>Back to the framed view: at once, or with a short ease.</summary>
        void ResetZoom(bool animate)
        {
            _tw.Stop(Cam);
            if (!animate || _zoom <= 1.001f) { _zoom = 1f; _pan = Vector2.zero; ApplyZoom(); return; }
            float z0 = _zoom;
            Vector2 p0 = _pan;
            _tw.Run(0.25f, p =>
            {
                _zoom = Mathf.Lerp(z0, 1f, p);     // p arrives eased
                _pan = Vector2.Lerp(p0, Vector2.zero, p);
                ApplyZoom();
            }, null, Cam);
        }

        // ---------------- Play ----------------

        int _shownMoves = -1, _shownLit = -1, _shownTotal = -1, _shownHints = -1, _shownUndos = -1;

        /// <summary>Numbers as text without allocating for the values a level actually shows.</summary>
        static readonly string[] Numbers = BuildNumbers(1000);
        static string[] BuildNumbers(int n) { var a = new string[n]; for (int i = 0; i < n; i++) a[i] = i.ToString(); return a; }
        static string Num(int v) => v >= 0 && v < Numbers.Length ? Numbers[v] : v.ToString();

        /// <summary>The tiles' rotations at the start, and the clock back to zero (a saved game restores its own time after).</summary>
        void CaptureStart()
        {
            var tiles = _level.Tiles;
            if (_startRot.Length != tiles.Length) _startRot = new int[tiles.Length];
            for (int i = 0; i < tiles.Length; i++) _startRot[i] = tiles[i].Rot;
            _playSeconds = 0f;
            _taps.Clear();
            _tapsWhole = true;
        }

        /// <summary>The clock runs while the board can be played; a long frame (back from the background) adds at most half a second.</summary>
        void TickPlayClock()
        {
            if (_state != State.Playing || _level == null || CardOpen || LessonTalking) return;
            _playSeconds += Mathf.Min(Time.unscaledDeltaTime, 0.5f);
            if (_weeklySlot > 0) TickWeeklyClock();
            if ((int)_playSeconds != _shownSecond) UpdateHud();
        }

        /// <summary>Only texts whose numbers changed are rebuilt; moves and time go through SetText, which does not allocate.</summary>
        void UpdateHud()
        {
            var hud = UI.Hud;
            int sec = (int)_playSeconds;
            if (_moves != _shownMoves || sec != _shownSecond)
            {
                if (_shownMoves < 0 || _statusFmt == null)   // a new level or language: the line's words
                    _statusFmt = Loc.T("MOVES") + " {0}  ·  <sprite name=\"clock\" tint=1> {1:00}:{2:00}";
                _shownMoves = _moves;
                _shownSecond = sec;
                hud.Status.SetText(_statusFmt, _moves, sec / 60, sec % 60);
            }
            int hints = HintBadge();
            if (hints != _shownHints)
            {
                _shownHints = hints;
                hud.HintCount.text = hints == AdBadge ? Loc.T("AD") : Num(hints);
            }
            if (_undosLeft != _shownUndos)
            {
                _shownUndos = _undosLeft;
                if (hud.UndoCount != null) hud.UndoCount.text = Num(_undosLeft);
            }
            hud.HintButton.interactable = CanHint;
            hud.UndoButton.interactable = _undosLeft > 0 && _undo.Count > 0;
            int lit = _board.LitLamps, total = _board.TotalLamps;
            if (lit == _shownLit && total == _shownTotal) return;
            _shownLit = lit;
            _shownTotal = total;
            if (hud.LampTray != null) { UpdateLampTray(); return; }
            hud.LampsLabel.text = string.Concat(Num(lit), " / ", Num(total), " ", Loc.T("lamps lit"));
            int n = 0;
            for (int i = 0; i < hud.LampDots.childCount; i++)
            {
                var dot = hud.LampDots.GetChild(i);
                if (dot == hud.DotTemplate.transform || !dot.gameObject.activeSelf) continue;
                var role = dot.GetComponent<ThemeRole>();
                if (role != null) { role.Role = n < lit ? UiRole.Accent : UiRole.Track; role.Apply(); }
                n++;
            }
        }

        void TapTile(int index)
        {
            if (_state != State.Playing || _busy || CardOpen) return;
            var tile = _level.Tiles[index];
            if (!FtueAllowsTap(index)) return;   // the tutorial lets only its own tiles turn
            if (tile.Locked) { GameAudio.Play(Sfx.Blocked); Haptics.Play(Haptics.Kind.Blocked); return; }   // a hint fixed this tile
            GameAudio.Play(Sfx.Rotate);
            Haptics.Play(Haptics.Kind.Turn);
            tile.Rot++;
            _moves++;
            _undo.Push(index);
            _taps.Add(index);
            LessonTapped(index);
            if (_moves == 4 && !CubeSave.SeenHowTo && !InFtue) { CubeSave.SeenHowTo = true; if (!(_group == 0 && _level.Number <= 3)) UI.Hud.Tip.text = (UI.Hud.LampTray == null && CubeSave.MixWins < MixFormulaWins ? MixFormula(_level.Colors) : null) ?? ""; }
            _board.AnimateRotation(index, 1);
            bool solved = _board.Refresh();
            if (!solved && _board.NewlyLitColor != 0) { GameAudio.Lamp(_board.NewlyLitColor); Haptics.Play(Haptics.Kind.Lamp); MascotOnLamp(_board.NewlyLitColor); }
            UpdateHud();
            if (solved) Win();
        }

        /// <summary>
        /// Turn the last tile the player turned back one step and take the move back. Each undo costs a rewarded ad
        /// and a level allows <see cref="UndosPerLevel"/> of them.
        /// </summary>
        void Undo()
        {
            if (_state != State.Playing || _busy || CardOpen || _undosLeft <= 0 || !CanUndo() || !FtueAllows(Wait.Undo)) return;
            if (FtueFreeHelp) { DoUndo(); LessonUndone(); return; }
            WithAd(AdPlacement.Undo, DoUndo);
        }

        /// <summary>There is a turn to take back (tiles a hint fixed since are skipped).</summary>
        bool CanUndo()
        {
            foreach (int index in _undo) if (!_level.Tiles[index].Locked) return true;
            return false;
        }

        void DoUndo()
        {
            if (_state != State.Playing || _undosLeft <= 0) return;
            while (_undo.Count > 0)
            {
                int index = _undo.Pop();
                var tile = _level.Tiles[index];
                if (tile.Locked) continue;              // a hint fixed this tile since
                tile.Rot += tile.Ports - 1;             // one step back, kept non-negative
                int tapAt = _taps.LastIndexOf(index);
                if (tapAt >= 0) _taps.RemoveAt(tapAt);
                _moves = Mathf.Max(0, _moves - 1);
                _undosLeft--;
                _undosUsed++;
                GameAudio.Play(Sfx.Undo);
                _board.AnimateRotation(index, -1);
                _board.Refresh();
                if (!InFtue) GameAnalytics.Log("undo_used", ("shape", GameData.Group(_group).id), ("level", _level.Number), ("left", _undosLeft));
                break;
            }
            UpdateHud();
        }

        /// <summary>
        /// Show the rewarded ad for <paramref name="placement"/>, then run <paramref name="reward"/>. The board takes no
        /// input while the ad is up; closing the ad early gives nothing, and no ad to show gives the reward for free.
        /// </summary>
        void WithAd(AdPlacement placement, System.Action reward)
        {
            _busy = true;
            RewardedAds.Show(placement,
                () => { _busy = false; reward(); },
                () => { _busy = false; });
        }

        void ShowHowTo() => ShowTip(Loc.T("How to play"),
            Loc.T("Drag to turn the shape. Tap a tile to rotate it.\n\nConnect every lamp to a power source of its colour. "
            + "When two sources share a wire their colours mix: Red + Blue = Purple, Red + Yellow = Orange, Blue + Yellow = Green.\n\n"
            + "Solve it with as few wasted moves as you can for three stars."), Loc.T("Got it"), null);

        /// <summary>Real levels take hints from the <see cref="HintBank"/>; the tutorial and the weekly challenge keep their own count.</summary>
        bool BankHints => !InFtue && _weeklySlot == 0;

        bool AdHintLeft => _adHints < GameData.Rules.hintAdsPerLevel;

        bool CanHint => BankHints ? HintBank.Count > 0 || AdHintLeft : _hintsLeft > 0;

        /// <summary>The hint button's badge: the hints in hand, or <see cref="AdBadge"/> when the next one comes from an ad.</summary>
        const int AdBadge = -2;
        int HintBadge()
        {
            if (!BankHints) return _hintsLeft;
            int bank = HintBank.Count;
            return bank > 0 ? bank : AdHintLeft ? AdBadge : 0;
        }

        /// <summary>
        /// Fix one wrong tile. Real levels spend a hint from the bank; with the bank empty a rewarded ad gives one,
        /// once a level (hintAdsPerLevel). The tutorial's hints are free.
        /// </summary>
        void UseHint()
        {
            if (_state != State.Playing || _busy || CardOpen || !HasHintTile() || !FtueAllows(Wait.Hint)) return;
            if (FtueFreeHelp) { if (_hintsLeft > 0) DoHint("free"); return; }
            if (!BankHints) { if (_hintsLeft > 0) WithAd(AdPlacement.Hint, () => DoHint("ad")); return; }
            if (HintBank.Spend()) { DoHint("bank"); return; }
            if (!AdHintLeft) return;
            WithAd(AdPlacement.Hint, () => { _adHints++; DoHint("ad"); });
        }

        bool HasHintTile()
        {
            foreach (var t in _level.Tiles) if (!t.Locked && Circuit.TapsToSolve(t) > 0) return true;
            return false;
        }

        void DoHint(string source)
        {
            if (_state != State.Playing || !BankHints && _hintsLeft <= 0) return;
            var candidates = new List<int>();
            var visibleFirst = new List<int>();
            Vector3 toCam = (Cam.transform.position - _board.transform.position).normalized;
            for (int i = 0; i < _level.Tiles.Length; i++)
            {
                var t = _level.Tiles[i];
                if (t.Locked || Circuit.TapsToSolve(t) == 0) continue;
                candidates.Add(i);
                if (Vector3.Dot(_board.NormalWorld(i), toCam) > 0.2f) visibleFirst.Add(i);
            }
            var pool = visibleFirst.Count > 0 ? visibleFirst : candidates;
            if (pool.Count == 0) return;
            int pick = pool[Random.Range(0, pool.Count)];
            var tile = _level.Tiles[pick];
            int turns = Circuit.TapsToSolve(tile);
            tile.Rot += turns;
            tile.Locked = true;
            if (!BankHints) _hintsLeft--;
            _hintsUsed++;
            GameAudio.Play(Sfx.Hint);
            if (!InFtue) GameAnalytics.Log("hint_used", ("shape", GameData.Group(_group).id), ("level", _level.Number),
                ("left", BankHints ? HintBank.Count : _hintsLeft), ("source", source));
            _board.AnimateRotation(pick, turns, 0.3f);
            bool solved = _board.Refresh();
            LessonHinted();
            if (!solved && _board.NewlyLitColor != 0) { GameAudio.Lamp(_board.NewlyLitColor); Haptics.Play(Haptics.Kind.Lamp); MascotOnLamp(_board.NewlyLitColor); }
            UpdateHud();
            if (solved) Win();
        }

        /// <summary>Expert (7) within the wasted moves allowed with no help, 6 with hints or undos, less past that (rules from the manifest).</summary>
        /// <summary>An Expert win (no hint, no undo) goes to the shape's leaderboard with its taps.</summary>
        void SubmitExpertWin(int points)
        {
            if (!LevelScore.IsExpert(points) || _hintsUsed + _undosUsed > 0 || !_tapsWhole || _taps.Count != _moves) return;
            int serial = GameData.SerialAt(_group, _level.Number);
            if (serial > 0) Ranks.SubmitShape(GameData.Group(_group).id, serial, _taps, _playSeconds);
        }

        /// <summary>The tutorial always ends on Expert (its Undo and hint are part of the lesson).</summary>
        int PointsFor() => _forcePoints >= 0 ? _forcePoints : InFtue ? LevelScore.Expert : LevelScore.Points(_moves, MinTaps(), _hintsUsed, _undosUsed, GameData.Rules, InFtue ? FtueGroup : GameData.Group(_group));

        /// <summary>Fewest taps from the start to the board as it is now.</summary>
        int MinTaps() => LevelScore.MinTaps(_level.Tiles, _startRot);

        void Win()
        {
            if (InFtue && !_ftueCard) { FtueWon(); return; }   // the tutorial shows its lit lamps first, then the card
            if (_weeklySlot > 0) { WeeklyWin(); return; }
            _busy = true;
            _state = State.Won;
            _spin = Vector2.zero;
            if (InFtue) HideNotes();
            else
            {
                if (_lessonMix != 0) { CubeSave.Tips |= CubeSave.TipMix(_lessonMix); _lessonMix = 0; }
                ClearNotes();
            }
            ResetZoom(true);   // the box breaks open in the framed view, so the stars fly from its centre
            int points = PointsFor();
            if (UI.Fx != null) UI.Fx.SelectWord(Loc.Current);   // XUẤT SẮC, PROFI, 達人... by language
            var fx = UI.Fx != null && !InFtue ? StreakFor(points) : (LevelScore.IsExpert(points) ? WinFx.Expert : WinFx.Stars);
            var wasOpen = new bool[GameData.GroupCount];
            for (int g = 0; g < wasOpen.Length; g++) wasOpen[g] = CubeSave.GroupOpen(g);
            bool real = !_cheat && !InFtue;
            // a level won at Expert for the first time counts towards a free hint
            bool firstExpert = real && LevelScore.IsExpert(points) && !LevelScore.IsExpert(CubeSave.Points(_group, _level.Number));
            if (real) { CubeSave.Complete(_group, _level.Number, points); CloudSave.MarkDirty(); }
            bool earnedHint = firstExpert && HintBank.AddExpert();
            if (earnedHint) GameAnalytics.Log("hint_earned", ("bank", HintBank.Count));
            if (real) SubmitExpertWin(points);
            if (InTrial) TrialWon();
            if (real && MixFormula(_level.Colors) != null) CubeSave.MixWins++;
            int newGroup = -1;
            for (int g = 0; g < wasOpen.Length && newGroup < 0; g++) if (!wasOpen[g] && CubeSave.GroupOpen(g)) newGroup = g;
            bool unlocksNext = newGroup >= 0;
            _unlockedGroup = newGroup;
            _attempt.Close();   // finished: no level_quit for this attempt
            if (real) GameAnalytics.Log("level_complete", LevelParams(("moves", _moves),
                ("par", _level.Par), ("waste", LevelScore.Waste(_moves, MinTaps())), ("stars", LevelScore.WholeStars(points)), ("expert", LevelScore.IsExpert(points)),
                ("hints", _hintsUsed), ("undos", _undosUsed), ("seconds", Mathf.RoundToInt(_playSeconds)), ("stars_total", CubeSave.TotalStarHalves / 2)));
            if (unlocksNext) GameAnalytics.Log("shape_unlocked", ("shape", GameData.Group(newGroup).id), ("stars_total", CubeSave.TotalStarHalves / 2),
                ("levels_total", TotalBeaten()));
            if (real) SetShapeProperties();
            _board.Celebrate();
            GameAudio.Play(Sfx.Win);
            GameAudio.Duck(3f);
            // the solved box winds up with a half turn, then breaks open and the result card comes up through the pieces
            var tr = _board.transform;
            Quaternion from = tr.rotation;
            var board = _board;
            _tw.Run(0.55f, p => tr.rotation = Quaternion.AngleAxis(200f * p * p, Vector3.up) * from, () =>
            {
                board.Shatter();
                if (fx == WinFx.Expert && UI.Fx != null) StartExpertWord();
                else if (fx == WinFx.Stars) LaunchStars(points);
                else if (fx == WinFx.Constellation) StartConstellations();
                else if (fx == WinFx.Comets || (fx == WinFx.Expert && UI.Fx == null)) ExpertBurst();
                Haptics.Play(Haptics.Kind.Win);
            }, tr);
            // the constellations are drawn over the broken box before the card comes up
            _tw.Run(0.55f + (fx == WinFx.Constellation ? ResultFx.ConstCardAt : ResultDelay), p => { }, () =>
            {
                _busy = false;
                var r = UI.Result;
                r.Caption.text = InFtue ? Loc.T("TUTORIAL")
                    : Loc.Upper(Loc.T(GameData.Group(_group).name)) + "  ·  " + Loc.F("LEVEL {0}", _level.Number);
                r.Title.text = Loc.T("Level complete");
                r.Stats[0].text = _moves.ToString();
                int played = (int)_playSeconds;
                r.Stats[1].SetText("{0:00}:{1:00}", played / 60, played % 60);   // time instead of par
                r.Stats[2].text = _board.LitLamps + "/" + _board.TotalLamps;
                bool expert = LevelScore.IsExpert(points);
                bool word = expert && UI.Fx != null;
                r.Badge.SetActive(expert && !word);           // Expert: the neon word (or the old badge), no stars
                r.Stars.gameObject.SetActive(!expert);
                if (!word && UI.Fx != null && UI.Fx.Word != null) UI.Fx.Word.gameObject.SetActive(false);
                // the stars say how well it went; the points and hint rule stay behind the scenes
                string body = unlocksNext ? Loc.F("New shape unlocked: {0}!", Loc.T(GameData.Group(newGroup).name)) : "";
                string hintNote = earnedHint ? Loc.T("+1 hint for your Expert wins!")
                    : firstExpert && HintBank.Credit < HintBank.PerHint ? Loc.F("Expert {0} / {1} towards a free hint", HintBank.Credit, HintBank.PerHint) : "";
                if (hintNote.Length == 0) hintNote = real ? TrialNudge() : TrialResultNote();
                r.Body.text = body.Length > 0 && hintNote.Length > 0 ? body + "\n" + hintNote : body + hintNote;
                // stars already in the air fill the row as they land; without them the row fills at once
                if (_starsInFlight == 0 && !expert) r.Stars.SetPoints(points);
                r.PrimaryLabel.text = Loc.T("Next level");
                UI.Dim.SetActive(true);
                r.Open();
                FtueOnResult();
                if (fx == WinFx.Constellation) RiseCard(r, ResultFx.ConstCardRise);   // rises in once the stars are drawn
                if (real) AppReview.Won(this, TotalWins());
                if (_starsInFlight == 0 && !expert)
                    for (int i = 0; i < points / 2; i++) GameAudio.Play(Sfx.Star, 1f + 0.12f * i, 0.3f + 0.25f * i);
                if (fx == WinFx.Comets && UI.Fx != null) StartComets();
                if (UI.Fx != null)
                    UI.Fx.ShowPraise(Praise.Pick(PraiseFor(fx, points)), fx == WinFx.Comets ? 2.6f : fx == WinFx.Expert ? 2.05f : fx == WinFx.Constellation ? ResultFx.ConstPraiseAfterCard : 1.0f);
            }, UI.Result);   // its own owner: a second run on the board's transform would cancel the wind-up
        }

        // ---------------- Stars flying from the box to the result card ----------------

        [Header("Win stars")]
        [Tooltip("Seconds from the box breaking to a star landing in its slot.")]
        public float StarFlightTime = 1.05f;
        [Tooltip("Seconds between one star leaving and the next.")]
        public float StarStagger = 0.12f;
        [Tooltip("How far the stars burst out of the box before they turn towards the card (canvas units).")]
        public float StarBurst = 320f;
        [Tooltip("Size of a star at the top of its flight, against its size in the slot.")]
        public float StarPeakScale = 1.3f;

        int _starsInFlight;

        static float EaseOutBack(float t) { float c = 1.7f, u = t - 1f; return 1f + (c + 1f) * u * u * u + c * u * u; }

        /// <summary>
        /// The earned stars burst out of the breaking box and, in one unbroken curve, fly into their slots
        /// on the result card, which comes up while they are in the air. Each slot fills as its star lands;
        /// a half star (an odd score) pops into the next slot after the last whole one.
        /// </summary>
        /// <summary>An Expert win: no stars fly; the result card shows the Expert badge. (The chosen effect comes here.)</summary>
        void ExpertBurst()
        {
            GameAudio.Play(Sfx.Unlock, 1.15f, 0.45f);
            Haptics.Play(Haptics.Kind.Win);
        }

        void LaunchStars(int points)
        {
            int count = points / 2;
            var fs = UI.FlyingStars;
            var row = UI.Result.Stars;
            _starsInFlight = 0;
            row.Set(0);
            if (fs == null || fs.Length == 0 || fs[0] == null || _board == null) return;
            count = Mathf.Min(count, Mathf.Min(fs.Length, row.Stars.Length));
            if (count <= 0) return;
            var parent = (RectTransform)fs[0].parent;
            var canvas = parent.GetComponentInParent<Canvas>().rootCanvas;
            var uiCam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            Vector2 screen = Cam.WorldToScreenPoint(_board.transform.position);
            if (!RectTransformUtility.ScreenPointToWorldPointInRectangle(parent, screen, uiCam, out var core)) return;
            float unit = parent.lossyScale.x;
            _starsInFlight = count;
            for (int i = 0; i < count; i++)
            {
                int k = i;
                var st = fs[k];
                var slot = row.Stars[k].rectTransform;
                // fan the burst out sideways and up so the stars never cross each other on the way
                float x = count == 1 ? 0f : -1f + 2f * k / (count - 1);
                Vector3 burst = new Vector3(x * 0.9f, 0.55f + 0.25f * (1f - Mathf.Abs(x)), 0f).normalized * StarBurst * unit;
                float spin = (x >= 0f ? -1f : 1f) * 360f;
                st.gameObject.SetActive(false);
                _tw.Run(StarStagger * k, p => { }, () =>
                {
                    st.gameObject.SetActive(true);
                    st.position = core;
                    st.localScale = Vector3.zero;
                    _tw.Run(StarFlightTime, p =>
                    {
                        // one cubic curve: out of the box along the burst, then down into the slot from above
                        Vector3 to = slot.position;    // follows the card while it is still sliding in
                        Vector3 c1 = core + burst * 1.6f;
                        Vector3 c2 = to + Vector3.up * (140f * unit);
                        float s = p * p * (3f - 2f * p) * 0.6f + p * 0.4f;    // gentle in and out, never stops
                        float q = 1f - s;
                        st.position = q * q * q * core + 3f * q * q * s * c1 + 3f * q * s * s * c2 + s * s * s * to;
                        // pop out big, then settle to the slot's own size as it arrives
                        float slotScale = slot.rect.width * slot.lossyScale.x / Mathf.Max(1f, st.rect.width * st.parent.lossyScale.x);
                        float grow = EaseOutBack(Mathf.Clamp01(p / 0.3f));
                        float settle = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((p - 0.45f) / 0.55f));
                        st.localScale = Vector3.one * Mathf.LerpUnclamped(0f, Mathf.Lerp(StarPeakScale * slotScale, slotScale, settle), grow);
                        st.localRotation = Quaternion.Euler(0f, 0f, spin * (1f - Mathf.SmoothStep(0f, 1f, p)));
                    }, () =>
                    {
                        st.gameObject.SetActive(false);
                        _starsInFlight = Mathf.Max(0, _starsInFlight - 1);
                        if (!UI.Result.gameObject.activeSelf) return;
                        row.Set(k + 1);
                        GameAudio.Play(Sfx.Star, 1f + 0.12f * k);
                        var pop = slot.transform;
                        _tw.Run(0.3f, p => pop.localScale = Vector3.one * (1f + 0.35f * Mathf.Sin(p * Mathf.PI) * (1f - p * 0.5f)), () => pop.localScale = Vector3.one, pop);
                        if (k == count - 1 && points % 2 == 1 && count < row.Stars.Length)
                        {
                            var halfSlot = row.Stars[count].transform;
                            _tw.Run(0.18f, p => { }, () =>
                            {
                                if (!UI.Result.gameObject.activeSelf) return;
                                row.SetPoints(points);
                                GameAudio.Play(Sfx.Star, 1f + 0.12f * count);
                                _tw.Run(0.3f, p => halfSlot.localScale = Vector3.one * (1f + 0.3f * Mathf.Sin(p * Mathf.PI)), () => halfSlot.localScale = Vector3.one, halfSlot);
                            }, row);
                        }
                    }, st);
                }, row.Stars[k]);
            }
        }

        // ---------------- Loop and input ----------------

        /// <summary>Cloud progress came in: refresh the menu being shown.</summary>
        void OnCloudMerged() { if (this != null && InMenus) DebugRefresh(); }

        void OnDestroy()
        {
            // static events outlive this object (play mode in the editor, tests)
            CubeSave.Merged -= OnCloudMerged;
            Loc.Changed -= OnLanguageChanged;
        }

        void Update()
        {
            RefitOnResize();
            float dt = Clock.Dt;
            CrashReports.Tick();
            if (_state != _reportedState) { _reportedState = _state; CrashReports.SetScreen(_state.ToString()); }
            RewardedAds.Tick();
            AppUpdates.Tick();
            CloudSave.Tick();
            Ranks.Tick();
            TickNames();
            TickContent();
            TickMascot();
            _tw.Tick(dt);
            HandlePointer(dt);
            TickLesson(dt);
            TickPlayClock();

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Back();

            // the Home cube keeps turning while the screen is touched; in play a press holds the board still
            if (_board != null && (!_pressed || _state == State.Home) && _spin.sqrMagnitude > 0.01f && !_busy)
            {
                Rotate(_spin.x * dt, _spin.y * dt);
                if (_state != State.Home) _spin *= Mathf.Exp(-4f * dt);
            }
        }

        void Rotate(float aroundUp, float aroundRight)
        {
            var tr = _board.transform;
            tr.rotation = Quaternion.AngleAxis(aroundUp, Cam.transform.up) * Quaternion.AngleAxis(aroundRight, Cam.transform.right) * tr.rotation;
        }

        bool CanZoom => _state == State.Playing && _board != null && !_busy && !CardOpen;

        /// <summary>
        /// Two fingers: pinch to zoom towards the point between them, move them together to pan. Until every finger
        /// is up again a pinch never turns into a spin or a tap. Mouse: wheel zooms at the pointer, right button pans.
        /// </summary>
        bool HandleZoom()
        {
            var ts = Touchscreen.current;
            int n = 0;
            Vector2 a = default, b = default;
            if (ts != null)
            {
                var touches = ts.touches;
                for (int i = 0; i < touches.Count; i++)
                {
                    if (!touches[i].press.isPressed) continue;
                    if (n == 0) a = touches[i].position.ReadValue();
                    else if (n == 1) b = touches[i].position.ReadValue();
                    n++;
                }
            }
            if (n >= 2 && CanZoom)
            {
                float d = (a - b).magnitude;
                Vector2 mid = (a + b) * 0.5f;
                if (!_pinching)
                {
                    _pinching = true;
                    _spin = Vector2.zero;
                    _pressed = true;
                    _dragging = true;   // the finger that went down first is no tap any more
                    _overUi = false;
                }
                else
                {
                    if (_pinchDist > 1f) ZoomAt(mid, _zoom * d / _pinchDist);
                    PanPixels(mid - _pinchMid);
                }
                _pinchDist = d;
                _pinchMid = mid;
                return true;
            }
            if (_pinching)
            {
                if (n == 0) { _pinching = false; _pressed = false; }
                return true;
            }

            var mouse = Mouse.current;
            // the wheel: also on emulators, where the mouse arrives as touches and the wheel only as scroll events
            float notches = WheelNotches(mouse);
            if (notches != 0f && CanZoom)
            {
                Vector2 at = mouse != null ? mouse.position.ReadValue() : (Vector2)UnityEngine.Input.mousePosition;
                if (at.x <= 0f && at.y <= 0f) at = new Vector2(Screen.width, Screen.height) * 0.5f;   // no pointer position: zoom at the middle
                if (!PointerOverUi(at)) { ZoomAt(at, _zoom * Mathf.Pow(WheelStep, notches)); HideZoomTip(); }
            }
            if (mouse == null || ts != null && ts.primaryTouch.press.isPressed) return false;
            Vector2 mp = mouse.position.ReadValue();
            if (mouse.rightButton.isPressed && CanZoom)
            {
                if (_rightPanning) PanPixels(mp - _rightLast);
                _rightPanning = true;
                _rightLast = mp;
            }
            else _rightPanning = false;
            return false;
        }

        /// <summary>Each notch of the mouse wheel zooms by this much.</summary>
        const float WheelStep = 1.18f;

        /// <summary>
        /// Wheel notches this frame, up = zoom in. Windows reports 120 per notch, Android and PC emulators about 1, so
        /// both are read as notches; the old input API is the fallback where no mouse device shows up.
        /// </summary>
        static float WheelNotches(Mouse mouse)
        {
            float w = mouse != null ? mouse.scroll.ReadValue().y : 0f;
            if (w == 0f)
            {
                try { w = UnityEngine.Input.mouseScrollDelta.y; }
                catch (System.InvalidOperationException) { w = 0f; }   // the old input API is turned off
            }
            if (w == 0f) return 0f;
            float n = Mathf.Abs(w) >= 10f ? w / 120f : w;
            return Mathf.Clamp(n, -4f, 4f);
        }

        void HandlePointer(float dt)
        {
            if (HandleZoom()) return;
            bool down = false;
            Vector2 pos = default;
            var ts = Touchscreen.current;
            if (ts != null && ts.primaryTouch.press.isPressed) { down = true; pos = ts.primaryTouch.position.ReadValue(); }
            else if (Mouse.current != null && Mouse.current.leftButton.isPressed) { down = true; pos = Mouse.current.position.ReadValue(); }

            if (down && !_pressed)
            {
                _pressed = true;
                _dragging = false;
                _pressPos = _lastPos = pos;
                _overUi = PointerOverUi(pos);
                if (!_overUi && _state == State.Playing) _spin = Vector2.zero;
            }
            else if (down && _pressed)
            {
                if (_overUi || _board == null || _state != State.Playing || _busy) { _lastPos = pos; return; }
                if (!_dragging && (pos - _pressPos).magnitude > _dragThreshold) _dragging = true;
                if (_dragging)
                {
                    Vector2 d = pos - _lastPos;
                    float degPerPixel = 220f / Mathf.Max(400f, Screen.height) / Mathf.Sqrt(_zoom);   // finer turns when zoomed in
                    float ax = -d.x * degPerPixel, ay = d.y * degPerPixel;
                    Rotate(ax, ay);
                    LessonSpun(Mathf.Abs(ax) + Mathf.Abs(ay));
                    if (dt > 0f) _spin = Vector2.Lerp(_spin, new Vector2(ax, ay) / dt, 0.5f);
                }
                _lastPos = pos;
            }
            else if (!down && _pressed)
            {
                _pressed = false;
                if (_overUi) return;
                if (!_dragging)
                {
                    if (_state == State.Playing) _spin = Vector2.zero;   // a tap must not stop the Home cube
                    TryTap(_lastPos);
                }
                else if (_spin.magnitude > 900f) _spin = _spin.normalized * 900f;
            }
        }

        void TryTap(Vector2 screenPos)
        {
            if (_state != State.Playing || _board == null) return;
            int index = _board.Pick(Cam.ScreenPointToRay(screenPos));
            if (index >= 0) { _lastEmptyTap = -1f; TapTile(index); return; }
            // two taps next to the board zoom back out
            float now = Clock.Now;
            if (_zoom > 1.02f && _lastEmptyTap >= 0f && now - _lastEmptyTap < DoubleTapTime && (screenPos - _lastEmptyTapPos).magnitude < _dragThreshold * 4f)
            {
                _lastEmptyTap = -1f;
                if (CanZoom) ResetZoom(true);
                return;
            }
            _lastEmptyTap = now;
            _lastEmptyTapPos = screenPos;
        }

        bool PointerOverUi(Vector2 pos)
        {
            var es = EventSystem.current;
            if (es == null) return false;
            if (_ped == null) _ped = new PointerEventData(es);
            _ped.position = pos;
            _uiHits.Clear();
            es.RaycastAll(_ped, _uiHits);
            return _uiHits.Count > 0;
        }

        // ---------------- Test hooks (used by the editor play-test) ----------------

        /// <summary>"dark", "light" or "system" (the phone's own light/dark setting, see <see cref="SystemTheme"/>).</summary>
        public void ApplyTheme(string mode)
        {
            bool light = mode == "light" || (mode == "system" && !SystemTheme.IsDark());
            var t = light ? LightTheme : DarkTheme;
            if (t == null) t = DarkTheme != null ? DarkTheme : LightTheme;
            if (t == null) return;
            Themes.Set(t);
            if (Cam != null) Cam.backgroundColor = t.CameraBackground;
            // bloom: dark theme on medium quality and up; off, the camera skips post-processing altogether
            bool bloom = t.Dark && BloomVolume != null && QualitySettings.GetQualityLevel() >= MinBloomQuality;
            if (BloomVolume != null) BloomVolume.enabled = bloom;
            var camData = Cam != null ? Cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() : null;
            if (camData != null) camData.renderPostProcessing = bloom;
            if (_board != null) _board.ApplyTheme();
            if (_board != null && UI.Hud.LampTray != null) UpdateLampTray(true);   // the energy colours change with the theme
        }

        public void SetTheme(string mode)
        {
            CubeSave.Settings.theme = mode;
            CubeSave.SaveSettings();
            ApplyTheme(mode);
            if (_state == State.Shapes) ShowShapes();
            else if (_state == State.Levels) ShowLevels(_group);
            else if (_state == State.Home)
            {
                var icon = GroupIcon(CubeSave.CurrentGroup);   // shape icons differ per theme
                if (icon != null) UI.Home.GroupIcon.sprite = icon;
            }
        }

        public string ThemeMode => CubeSave.Settings.theme;

        public void DebugStart(int group, int level) => StartLevel(group, level, true);
        public void DebugHome() => ShowHome();
        /// <summary>Redraw the open menu screen after a cheat changed progress.</summary>
        public void DebugRefresh()
        {
            if (_state == State.Home) ShowHome();
            else if (_state == State.Shapes) ShowShapes();
            else if (_state == State.Levels) ShowLevels(_group);
            else if (_state == State.Weekly) ShowWeekly(_weekGroup);
        }
        public void DebugShowShapes() => ShowShapes();
        public void DebugShowLevels(int group) => ShowLevels(group);
        public void DebugWin() { if (_state == State.Playing) Win(); }

        int _forcePoints = -1;

        /// <summary>Debug results to win with, in the debug menu's button order.</summary>
        public static readonly string[] DebugResults = { "1.5 stars", "2.5 stars", "3 stars", "3-star streak", "Expert", "Expert streak" };

        /// <summary>
        /// Win the level in play (or start <paramref name="group"/> / <paramref name="level"/> first) with a set result, so
        /// every result screen can be checked: <see cref="DebugResults"/> lists the kinds. The streak counters are set
        /// for that one win and then put back, and nothing is saved.
        /// </summary>
        public void DebugWinAs(int kind, int group, int level)
        {
            if (_state == State.Playing && !_busy) { WinAs(kind); return; }
            if (_state == State.Playing) return;
            StartLevel(group, level, true);
            _tw.Run(0.8f, p => { }, () => { if (_state == State.Playing && !_busy) WinAs(kind); }, UI.Hud);   // a moment to see the board
        }

        void WinAs(int kind)
        {
            int[] points = { 3, 5, GameData.Rules.parScore, GameData.Rules.parScore, LevelScore.Expert, LevelScore.Expert };
            int es = PlayerPrefs.GetInt(ExpertStreakKey, 0), ss = PlayerPrefs.GetInt(StarStreakKey, 0);
            PlayerPrefs.SetInt(ExpertStreakKey, kind == 5 ? CometStreak - 1 : 0);
            PlayerPrefs.SetInt(StarStreakKey, kind == 3 ? ConstellationStreak - 1 : 0);
            _cheat = true;
            _forcePoints = points[Mathf.Clamp(kind, 0, points.Length - 1)];
            try { Win(); }
            finally
            {
                _forcePoints = -1;
                PlayerPrefs.SetInt(ExpertStreakKey, es); PlayerPrefs.SetInt(StarStreakKey, ss);
            }
        }
    }
}
