using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CircuitCube.UI
{
    /// <summary>
    /// Bottom sheet "Language" (1.6.0) inside the settings card: one button per language, written in that language's
    /// own name, in the order of <see cref="CircuitCube.Game.Loc.Languages"/>. Tapping the dim backdrop closes it.
    /// Built by Tools/Circuit Cube/Art V2/Build 1.6.0 Languages UI; run by <see cref="SettingsCard"/>.
    /// </summary>
    public sealed class LanguageSheet : MonoBehaviour
    {
        public RectTransform Panel;
        public TMP_Text Title;
        public Button Backdrop;
        [Tooltip("Language buttons in the order of Loc.Languages.")]
        public Button[] Items = new Button[0];
    }
}
