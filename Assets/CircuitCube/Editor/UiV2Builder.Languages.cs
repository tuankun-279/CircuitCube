using System.Collections.Generic;
using CircuitCube.Game;
using CircuitCube.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace CircuitCube.EditorTools
{
    public static partial class UiV2Builder
    {
        const string CjkFontDir = "Assets/CircuitCube/Art/Fonts/Cjk";
        static readonly string[] CjkFamilies = { "NotoSansJP", "NotoSansKR" };

        /// <summary>
        /// Version 1.6.0 languages: the two-way language segment in Settings becomes one button that shows the current
        /// language (in its own name), and a new Language sheet inside the settings card lists all nine languages in
        /// two columns. Run <see cref="CjkFallbackFonts"/> first so the Japanese and Korean names show. Safe to run again.
        /// </summary>
        [MenuItem("Tools/Circuit Cube/Art V2/Build 1.6.0 Languages UI")]
        public static void Ui160Languages()
        {
            var root = PrefabUtility.LoadPrefabContents(UiPrefab);
            try
            {
                var st = root.GetComponent<UIRoot>().Settings;
                var panel = st.Panel;
                var seg = panel.Find("Language") as RectTransform;
                if (seg == null) { Debug.LogError("[CircuitCube] Settings/Panel/Language not found; run the 1.2.0 UI build first."); return; }

                // the segment keeps its place and size; its two buttons become one picker button
                for (int i = seg.childCount - 1; i >= 0; i--) Object.DestroyImmediate(seg.GetChild(i).gameObject);
                var bg = seg.GetComponent<ThemeRole>();
                if (bg != null) { bg.Role = UiRole.Track; bg.Alpha = 0.55f; }
                var pick = Fresh(seg, "Pick", Vector2.zero, Vector2.one, Half, Vector2.zero, new Vector2(-12, -14));
                Img(pick, S("ui_pill"), UiRole.Card, true);
                st.LanguageValue = Label(pick, "Value", Vector2.zero, Vector2.one, new Vector2(0, 0.5f), new Vector2(40, 0), new Vector2(-120, 0),
                    "English", 34, UiRole.Text, TextAnchor.MiddleLeft);
                st.LanguageValue.fontStyle = FontStyles.Bold;
                st.LanguageValue.raycastTarget = false;
                var chevron = Label(pick, "Chevron", new Vector2(1, 0), new Vector2(1, 1), new Vector2(1, 0.5f), new Vector2(-36, 0), new Vector2(60, 0),
                    "›", 52, UiRole.TextMuted);
                chevron.raycastTarget = false;
                st.LanguagePick = pick.gameObject.AddComponent<Button>();
                pick.gameObject.AddComponent<UiClickSound>();
                st.LanguageButtons = new Button[0];

                st.LanguageSheet = LanguageSheetCard(st.transform);
                foreach (var t in st.LanguageSheet.GetComponentsInChildren<TMP_Text>(true))
                    if (t.name == "Title" && t.GetComponent<LocText>() == null) t.gameObject.AddComponent<LocText>();
                EditorUtility.SetDirty(st);
                PrefabUtility.SaveAsPrefabAsset(root, UiPrefab);
                Debug.Log("[CircuitCube] 1.6.0 Languages UI built (" + Loc.Languages.Length + " languages).");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
        }

        static LanguageSheet LanguageSheetCard(Transform card)
        {
            var c = Fresh(card, "LanguageSheet", Vector2.zero, Vector2.one, Half, Vector2.zero, Vector2.zero);
            var sheet = c.gameObject.AddComponent<LanguageSheet>();
            var dim = Fresh(c, "Backdrop", Vector2.zero, Vector2.one, Half, Vector2.zero, new Vector2(400, 400));
            Img(dim, null, UiRole.Dim);
            sheet.Backdrop = dim.gameObject.AddComponent<Button>();
            sheet.Backdrop.transition = Selectable.Transition.None;

            int n = Loc.Languages.Length, rows = (n + 1) / 2;
            const float pad = 66f, rowH = 112f, gap = 18f, top = 190f;
            float h = top + rows * (rowH + gap) + 60f;
            var p = Fresh(c, "Panel", new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, -80), new Vector2(0, h + 80));
            Round(p, S("ui_card"), UiRole.Card, 78, h);
            sheet.Panel = p;
            var t = Fresh(p, "Content", new Vector2(0, 1), Vector2.one, TopC, Vector2.zero, new Vector2(0, h));
            Pic(t, "Handle", TopC, TopC, TopC, new Vector2(0, -28), new Vector2(122, 14), S("ui_pill"), UiRole.Track, true).pixelsPerUnitMultiplier = PillScale(14);
            sheet.Title = Label(t, "Title", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(pad, -80), new Vector2(-2 * pad, 80), "Language", 60, UiRole.Text, TextAnchor.MiddleLeft);
            Heavy(sheet.Title);

            var list = Fresh(t, "List", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -top), new Vector2(-2 * pad, rows * (rowH + gap) + gap));
            Img(list, S("ui_card"), UiRole.Track, true).GetComponent<ThemeRole>().Alpha = 0.35f;
            list.GetComponent<Image>().raycastTarget = false;
            sheet.Items = new Button[n];
            for (int i = 0; i < n; i++)
            {
                int col = i % 2, row = i / 2;
                var b = Fresh(list, Loc.Languages[i], new Vector2(col * 0.5f, 1), new Vector2(col * 0.5f + 0.5f, 1), new Vector2(0.5f, 1),
                    new Vector2(col == 0 ? -gap / 4 : gap / 4, -gap - row * (rowH + gap)), new Vector2(-gap * 1.5f, rowH));
                var bgImg = Img(b, S("ui_pill"), i == 0 ? UiRole.Card : UiRole.Transparent, true);
                var l = Label(b, "Label", Vector2.zero, Vector2.one, Half, Vector2.zero, Vector2.zero, Loc.Names[i], 40, i == 0 ? UiRole.Text : UiRole.TextMuted);
                l.fontStyle = FontStyles.Bold;
                l.raycastTarget = false;
                bgImg.raycastTarget = true;
                sheet.Items[i] = b.gameObject.AddComponent<Button>();
                b.gameObject.AddComponent<UiClickSound>();
            }
            c.gameObject.SetActive(false);
            return sheet;
        }

        /// <summary>
        /// Japanese and Korean fallback fonts: a dynamic TMP font asset for each subset font in Art/Fonts/Cjk
        /// (made by Tools/Lang/lang_tool.py fonts), added as fallbacks to every Inter asset. Regular backs
        /// Inter-Regular; Bold backs Inter-SemiBold and Inter-ExtraBold. Safe to run again.
        /// </summary>
        [MenuItem("Tools/Circuit Cube/Languages/Build CJK Fallback Fonts")]
        public static void CjkFallbackFonts()
        {
            var regular = new List<TMP_FontAsset>();
            var bold = new List<TMP_FontAsset>();
            foreach (var family in CjkFamilies)
            {
                var r = CjkAsset(family + "-Regular");
                var b = CjkAsset(family + "-Bold");
                if (r != null) regular.Add(r);
                if (b != null) bold.Add(b);
            }
            if (regular.Count == 0) { Debug.LogError("[CircuitCube] No fonts in " + CjkFontDir + ": run python Tools/Lang/lang_tool.py fonts first."); return; }
            AddFallbacks("Assets/CircuitCube/Art/Fonts/Inter-Regular SDF.asset", regular);
            AddFallbacks("Assets/CircuitCube/Art/Fonts/Inter-SemiBold SDF.asset", bold.Count > 0 ? bold : regular);
            AddFallbacks("Assets/CircuitCube/Art/Fonts/Inter-ExtraBold SDF.asset", bold.Count > 0 ? bold : regular);
            AssetDatabase.SaveAssets();
            Debug.Log("[CircuitCube] CJK fallback fonts ready: " + regular.Count + " regular, " + bold.Count + " bold.");
        }

        static TMP_FontAsset CjkAsset(string name)
        {
            string ttf = CjkFontDir + "/" + name + ".ttf", path = CjkFontDir + "/" + name + " SDF.asset";
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (existing != null) return existing;
            var font = AssetDatabase.LoadAssetAtPath<Font>(ttf);
            var like = UiText.SemiBold;
            if (font == null || like == null) return null;
            var fi = like.faceInfo;
            var fa = TMP_FontAsset.CreateFontAsset(font, fi.pointSize > 0 ? Mathf.RoundToInt(fi.pointSize) : 90, like.atlasPadding, like.atlasRenderMode,
                like.atlasWidth, like.atlasHeight, AtlasPopulationMode.Dynamic, true);
            fa.name = name + " SDF";
            AssetDatabase.CreateAsset(fa, path);
            fa.material.name = fa.name + " Material";
            AssetDatabase.AddObjectToAsset(fa.material, fa);
            foreach (var tex in fa.atlasTextures)
            {
                tex.name = fa.name + " Atlas";
                AssetDatabase.AddObjectToAsset(tex, fa);
            }
            // glyphs are added while playing and dropped from the build; the small subset font fills them in again
            var so = new SerializedObject(fa);
            var clear = so.FindProperty("m_ClearDynamicDataOnBuild");
            if (clear != null) { clear.boolValue = true; so.ApplyModifiedPropertiesWithoutUndo(); }
            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
            return fa;
        }

        static void AddFallbacks(string interAsset, List<TMP_FontAsset> fonts)
        {
            var inter = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(interAsset);
            if (inter == null) { Debug.LogWarning("[CircuitCube] Font asset not found: " + interAsset); return; }
            if (inter.fallbackFontAssetTable == null) inter.fallbackFontAssetTable = new List<TMP_FontAsset>();
            foreach (var f in fonts)
                if (!inter.fallbackFontAssetTable.Contains(f)) inter.fallbackFontAssetTable.Add(f);
            EditorUtility.SetDirty(inter);
        }
    }
}
