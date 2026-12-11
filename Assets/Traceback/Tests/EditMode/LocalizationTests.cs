using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Traceback.Core;

namespace Traceback.Tests
{
    [TestFixture]
    public class LocalizationTests
    {
        private static TextCatalog RealCatalog()
        {
            return TextCatalog.Load(File.ReadAllText(TestPaths.ContentFile("traceback_text.json")));
        }

        private static ContentDb RealContent()
        {
            return ContentLoader.Load(File.ReadAllText(TestPaths.ContentFile("traceback_content.json")));
        }

        private static SortedSet<int> Placeholders(string text)
        {
            var set = new SortedSet<int>();
            foreach (Match m in Regex.Matches(text, @"\{(\d+)\}"))
            {
                set.Add(int.Parse(m.Groups[1].Value));
            }

            return set;
        }

        [Test]
        public void RealCatalog_LoadsWithBothLanguages()
        {
            TextCatalog catalog = RealCatalog();
            CollectionAssert.AreEqual(new[] { "en", "fa" }, catalog.Languages);
            Assert.AreEqual(0, catalog.MissingKeys("fa").Count);
        }

        [Test]
        public void RealCatalog_HasEveryNameKeyInBothLanguages()
        {
            TextCatalog catalog = RealCatalog();
            ContentDb db = RealContent();
            var keys = new List<string>();
            foreach (CardDef c in db.Cards.Values) keys.Add(c.NameKey);
            foreach (EnemyDef e in db.Enemies.Values) keys.Add(e.NameKey);
            foreach (NodeDef n in db.Nodes.Values) keys.Add(n.NameKey);
            Assert.AreEqual(18, keys.Count);
            foreach (string key in keys)
            {
                Assert.IsTrue(catalog.Has("en", key), "en missing " + key);
                Assert.IsTrue(catalog.Has("fa", key), "fa missing " + key);
            }
        }

        [Test]
        public void RealCatalog_PlaceholdersMatchBetweenLanguages()
        {
            TextCatalog catalog = RealCatalog();
            string json = File.ReadAllText(TestPaths.ContentFile("traceback_text.json"));
            JsonNode en = Json.Parse(json)["en"];
            foreach (string key in en.Keys)
            {
                CollectionAssert.AreEqual(
                    Placeholders(en[key].AsString()),
                    Placeholders(catalog.Get("fa", key)),
                    "placeholders differ for " + key);
            }
        }

        [Test]
        public void Get_FallsBackToEnglishThenToBracketedKey()
        {
            TextCatalog catalog = TextCatalog.Load(
                "{\"en\": {\"a\": \"A {0}\", \"b\": \"B\"}, \"fa\": {\"a\": \"X {0}\"}}");
            Assert.AreEqual("X 1", catalog.Get("fa", "a", 1));
            Assert.AreEqual("B", catalog.Get("fa", "b"));
            Assert.AreEqual("[missing.key]", catalog.Get("fa", "missing.key"));
            Assert.AreEqual("B", catalog.Get("de", "b"));
            CollectionAssert.AreEqual(new[] { "b" }, catalog.MissingKeys("fa"));
        }

        [Test]
        public void Load_RejectsBadShapes()
        {
            Assert.Throws<ContentException>(() => TextCatalog.Load("[]"));
            Assert.Throws<ContentException>(() => TextCatalog.Load("{\"en\": []}"));
            Assert.Throws<ContentException>(() => TextCatalog.Load("{\"en\": {\"a\": 1}}"));
        }

        [Test]
        public void Get_FormatsExample()
        {
            Assert.AreEqual("Integrity 24/30", RealCatalog().Get("en", "ui.combat.integrity", 24, 30));
        }

        [TestCase("card.signal_spike", "Deal 6 damage\nTrace +9")]
        [TestCase("card.mirror_shell", "Gain 6 Shield")]
        [TestCase("card.echo_buffer", "Gain 4 Shield\nDraw 1 card\nTrace +2")]
        [TestCase("card.deep_freeze", "Gain 8 Shield\nTrace -18")]
        [TestCase("card.overclock", "Gain 1 Bandwidth (max 6)\nTrace +7")]
        public void CardText_English(string cardId, string expected)
        {
            ContentDb db = RealContent();
            Assert.AreEqual(expected, CardText.Describe(db.Cards[cardId], db.Rules, RealCatalog(), "en"));
        }

        [Test]
        public void CardText_WithoutRules_UsesUncappedBandwidth()
        {
            ContentDb db = RealContent();
            Assert.AreEqual("Gain 1 Bandwidth\nTrace +7", CardText.Describe(db.Cards["card.overclock"], RealCatalog(), "en"));
        }

        [Test]
        public void IntentText_English()
        {
            Assert.AreEqual("Attack 6", IntentText.Describe(new IntentDef(IntentKind.Attack, 6), RealCatalog(), "en"));
            Assert.AreEqual("Shield 7", IntentText.Describe(new IntentDef(IntentKind.Shield, 7), RealCatalog(), "en"));
            Assert.AreEqual("Trace +9", IntentText.Describe(new IntentDef(IntentKind.Trace, 9), RealCatalog(), "en"));
        }

        [Test]
        public void Digits_LocalizesOnlyForPersian()
        {
            Assert.AreEqual("Trace ۴۵٪", Digits.Localize("Trace 45%", "fa"));
            Assert.AreEqual("Trace 45%", Digits.Localize("Trace 45%", "en"));
            Assert.IsNull(Digits.Localize(null, "fa"));
        }
    }
}
