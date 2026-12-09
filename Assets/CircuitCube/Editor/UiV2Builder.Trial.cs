using CircuitCube.Game;
using CircuitCube.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace CircuitCube.EditorTools
{
    public static partial class UiV2Builder
    {
        /// <summary>
        /// Shape trial button on the shape card: a primary pill in the blurb's place, shown on the next locked shape
        /// ("Try 3 levels" with an AD badge / "Continue trial · 1 / 3"). Safe to run again.
        /// </summary>
        [MenuItem("Tools/Circuit Cube/Art V2/Build Shape Trial Button")]
        public static void ShapeTrialUi()
        {
            const string CardPrefab = "Assets/CircuitCube/Prefabs/UI/ShapeCard.prefab";
            var card = PrefabUtility.LoadPrefabContents(CardPrefab);
            try
            {
                // the blurb's box: left 300, top -108, 620 wide; the hint line sits below it
                var b = Fresh(card.transform, "TrialButton", new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(300, -116), new Vector2(620, 92));
                Img(b, S("ui_button"), UiRole.Primary, true);
                Pic(b, "Icon", new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(26, 0), new Vector2(44, 44), Icon("icon_play"), UiRole.OnPrimary);
                var label = Label(b, "Label", Vector2.zero, Vector2.one, Half, new Vector2(-8, 0), new Vector2(-188, -12), "Try 3 levels", 34, UiRole.OnPrimary);
                label.enableAutoSizing = true;
                label.fontSizeMin = 24;
                label.fontSizeMax = 34;
                label.raycastTarget = false;
                // AD badge at the right end, like the hint button's AD count: the player sees an ad comes first
                var ad = Fresh(b, "AdBadge", new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-20, 0), new Vector2(76, 48));
                Img(ad, S("ui_pill"), UiRole.OnPrimary, true).raycastTarget = false;
                ad.GetComponent<Image>().pixelsPerUnitMultiplier = PillScale(48);
                var adText = Label(ad, "Label", Vector2.zero, Vector2.one, Half, Vector2.zero, Vector2.zero, "AD", 26, UiRole.Primary);
                adText.fontStyle = TMPro.FontStyles.Bold;
                adText.raycastTarget = false;
                if (adText.GetComponent<LocText>() == null) adText.gameObject.AddComponent<LocText>();
                var button = b.gameObject.AddComponent<Button>();
                b.gameObject.SetActive(false);
                var sc = card.GetComponent<ShapeCard>();
                sc.TrialButton = button;
                sc.TrialLabel = label;
                sc.TrialAd = ad.gameObject;
                PrefabUtility.SaveAsPrefabAsset(card, CardPrefab);
            }
            finally { PrefabUtility.UnloadPrefabContents(card); }
            AssetDatabase.SaveAssets();
            Debug.Log("[CircuitCube] Shape trial button built.");
        }
    }
}
