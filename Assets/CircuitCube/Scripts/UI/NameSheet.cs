using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CircuitCube.UI
{
    /// <summary>
    /// Bottom sheet "Your name on the boards": a name field that takes letters, numbers and _ only (up to
    /// <see cref="MaxLength"/>), the #tag the service adds, a count, the Play Games note, Save and Not now.
    /// 1.5.0: a line under the count for a refused name, and "By continuing you agree to the Terms" (a link).
    /// </summary>
    public sealed class NameSheet : MonoBehaviour
    {
        public const int MaxLength = 20;

        public RectTransform Panel;
        public TMP_InputField Input;
        public TMP_Text Tag, Count, Note;
        public Button Save, NotNow;
        public TMP_Text Title, Error;
        [Tooltip("The Terms line: opens TERMS.md.")]
        public Button Terms;

        static readonly string[] Counts = BuildCounts();

        const float KeyboardGap = 24f;     // canvas units between the keyboard and the lowest control we keep visible
        const float LiftSpeed = 14f;       // how fast the panel follows the keyboard (1/s, exponential)
        const float KeyboardPoll = 0.1f;   // seconds between keyboard height reads (the Android read allocates)

        static readonly Vector3[] Corners = new Vector3[4];
        float _baseY, _lift, _keyboardPx, _nextPoll;
        Canvas _canvas;

        static string[] BuildCounts()
        {
            var a = new string[MaxLength + 1];
            for (int i = 0; i <= MaxLength; i++) a[i] = i + " / " + MaxLength;
            return a;
        }

        void Awake()
        {
            Input.characterLimit = MaxLength;
            Input.onValidateInput = (text, index, c) => char.IsLetterOrDigit(c) || c == '_' ? c : '\0';
            Input.onValueChanged.AddListener(ShowCount);
            // type straight into the field: the panel moves above the keyboard instead of Android's own input bar
            Input.shouldHideMobileInput = true;
            _baseY = Panel.anchoredPosition.y;
            _canvas = GetComponentInParent<Canvas>().rootCanvas;
        }

        void OnDisable()
        {
            _lift = 0f;
            _keyboardPx = 0f;
            Panel.anchoredPosition = new Vector2(Panel.anchoredPosition.x, _baseY);
        }

        void Update()
        {
            if (Time.unscaledTime >= _nextPoll)
            {
                _nextPoll = Time.unscaledTime + KeyboardPoll;
                _keyboardPx = Input.isFocused ? KeyboardHeightPx() : 0f;
            }
            float target = _keyboardPx > 0f ? LiftFor(_keyboardPx) : 0f;
            if (Mathf.Abs(target - _lift) < 0.5f) _lift = target;
            else _lift = Mathf.Lerp(_lift, target, 1f - Mathf.Exp(-LiftSpeed * Time.unscaledDeltaTime));
            Panel.anchoredPosition = new Vector2(Panel.anchoredPosition.x, _baseY + _lift);
        }

        /// <summary>
        /// Canvas units to raise the panel so Save (or at least the name field) sits above a keyboard
        /// <paramref name="keyboardPx"/> screen pixels tall, never pushing the panel's top off the screen.
        /// </summary>
        float LiftFor(float keyboardPx)
        {
            float scale = _canvas.scaleFactor;
            if (scale <= 0f) return 0f;
            float keyboardTop = keyboardPx / scale + KeyboardGap;
            // bottoms and panel top in canvas units from the screen bottom, with the panel at rest
            float field = BottomOf((RectTransform)Input.transform, scale) - _lift;
            float save = BottomOf((RectTransform)Save.transform, scale) - _lift;
            Panel.GetWorldCorners(Corners);
            float top = ScreenY(Corners[1], scale) - _lift;
            float room = Screen.height / scale - top;               // how far the panel can go up and stay on screen
            float lift = Mathf.Min(keyboardTop - save, room);        // Save above the keyboard if it fits
            lift = Mathf.Max(lift, keyboardTop - field);             // the name field always above it
            return Mathf.Max(0f, lift);
        }

        float BottomOf(RectTransform rt, float scale)
        {
            rt.GetWorldCorners(Corners);
            return ScreenY(Corners[0], scale);
        }

        float ScreenY(Vector3 world, float scale)
        {
            var cam = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;
            return RectTransformUtility.WorldToScreenPoint(cam, world).y / scale;
        }

        /// <summary>The on-screen keyboard's height in screen pixels, 0 when it is hidden.</summary>
        static float KeyboardHeightPx()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                // the window's visible frame ends where the keyboard starts: more reliable than TouchScreenKeyboard.area
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var window = activity.Call<AndroidJavaObject>("getWindow"))
                using (var view = window.Call<AndroidJavaObject>("getDecorView"))
                using (var rect = new AndroidJavaObject("android.graphics.Rect"))
                {
                    view.Call("getWindowVisibleDisplayFrame", rect);
                    int viewH = view.Call<int>("getHeight");
                    int bottom = rect.Get<int>("bottom");
                    if (viewH <= 0) return 0f;
                    float px = (viewH - bottom) * (float)Screen.height / viewH;
                    return px > Screen.height * 0.12f ? px : 0f;   // ignore a navigation bar alone
                }
            }
            catch (System.Exception) { return 0f; }
#else
            return TouchScreenKeyboard.visible ? TouchScreenKeyboard.area.height : 0f;
#endif
        }

        public void Open(string name, string tag, string note, string title = null)
        {
            gameObject.SetActive(true);
            if (Title != null && title != null) Title.text = title;
            ShowError(null);
            Input.text = name ?? "";
            Tag.text = tag ?? "";
            Note.text = note;
            ShowCount(Input.text);
        }

        /// <summary>Why the server refused the name; null hides the line.</summary>
        public void ShowError(string text)
        {
            if (Error == null) return;
            Error.gameObject.SetActive(!string.IsNullOrEmpty(text));
            Error.text = text ?? "";
        }

        void ShowCount(string text)
        {
            ShowError(null);
            int n = Mathf.Clamp(text != null ? text.Length : 0, 0, MaxLength);
            Count.text = Counts[n];
            Save.interactable = n > 0;
        }
    }
}
