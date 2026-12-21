using System.Collections.Generic;
using System.Text.RegularExpressions;
using CircuitCube.Game;
using NUnit.Framework;
using UnityEngine;

namespace CircuitCube.Tests
{
    /// <summary>1.6.0: the nine languages, the phone language pick and the translation files in Resources/Lang.</summary>
    public class LanguageTests
    {
        static readonly Regex Placeholder = new Regex(@"\{\d+\}");
        static readonly Regex Tag = new Regex(@"<[^<>]+>");

        [Test]
        public void EveryLanguageHasItsOwnName()
        {
            Assert.AreEqual(Loc.Languages.Length, Loc.Names.Length);
            Assert.AreEqual(9, Loc.Languages.Length);
            Assert.AreEqual("en", Loc.Languages[0]);
            Assert.AreEqual(new HashSet<string>(Loc.Languages).Count, Loc.Languages.Length);
        }

        [Test]
        public void PhoneLanguagePicksTheGameLanguage()
        {
            Assert.AreEqual("vi", Loc.FromSystem(SystemLanguage.Vietnamese));
            Assert.AreEqual("de", Loc.FromSystem(SystemLanguage.German));
            Assert.AreEqual("pt", Loc.FromSystem(SystemLanguage.Portuguese));
            Assert.AreEqual("ja", Loc.FromSystem(SystemLanguage.Japanese));
            Assert.AreEqual("ko", Loc.FromSystem(SystemLanguage.Korean));
            Assert.AreEqual("en", Loc.FromSystem(SystemLanguage.Russian));
            Assert.AreEqual("en", Loc.FromSystem(SystemLanguage.English));
        }

        [Test]
        public void TranslationFilesCoverEveryTextAndKeepPlaceholders()
        {
            foreach (var code in Loc.Languages)
            {
                if (code == "en" || code == "vi") continue;
                var asset = Resources.Load<TextAsset>("Lang/" + code);
                Assert.IsNotNull(asset, "missing Resources/Lang/" + code + ".json");
                var file = JsonUtility.FromJson<LangFile>(asset.text);
                Assert.AreEqual(code, file.code);
                var table = Loc.TableFor(code);
                foreach (var pair in LocVi.Table)
                {
                    string en = pair.Key;
                    Assert.IsTrue(table.TryGetValue(en, out var tr), code + " has no translation for: " + en);
                    Assert.AreEqual(Sorted(Placeholder, en), Sorted(Placeholder, tr), code + " placeholders: " + en);
                    Assert.AreEqual(Sorted(Tag, en), Sorted(Tag, tr), code + " tags: " + en);
                    Assert.DoesNotThrow(() => string.Format(tr, 1, 2, 3), code + " format: " + tr);
                }
            }
        }

        static string Sorted(Regex re, string s)
        {
            var list = new List<string>();
            foreach (Match m in re.Matches(s)) list.Add(m.Value);
            list.Sort(System.StringComparer.Ordinal);
            return string.Join("|", list);
        }
    }
}
