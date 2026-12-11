using System;
using System.IO;
using NUnit.Framework;
using Traceback.Core;

namespace Traceback.Tests
{
    [TestFixture]
    public class ContentTests
    {
        private static string RealText()
        {
            return File.ReadAllText(TestPaths.ContentFile("traceback_content.json"));
        }

        private static string ReplaceFirst(string text, string oldValue, string newValue)
        {
            int index = text.IndexOf(oldValue, StringComparison.Ordinal);
            Assert.IsTrue(index >= 0, "Test setup: '" + oldValue + "' not found.");
            return text.Substring(0, index) + newValue + text.Substring(index + oldValue.Length);
        }

        [Test]
        public void RealFile_LoadsWithExpectedCounts()
        {
            ContentDb db = ContentLoader.Load(RealText());
            Assert.AreEqual(10, db.Cards.Count);
            Assert.AreEqual(4, db.Enemies.Count);
            Assert.AreEqual(4, db.Nodes.Count);
            Assert.AreEqual(10, db.StarterDeck.Count);
            Assert.AreEqual(6, db.RewardPool.Count);
            Assert.AreEqual("node.relay_gate", db.StartNodeId);
            Assert.AreEqual(1, db.SchemaVersion);
        }

        [Test]
        public void RealFile_ValidatesWithNoMessages()
        {
            ContentDb db = ContentLoader.Load(RealText());
            CollectionAssert.IsEmpty(ContentValidator.Validate(db));
        }

        [Test]
        public void RealFile_RulesMatchFile()
        {
            RulesDef rules = ContentLoader.Load(RealText()).Rules;
            Assert.AreEqual(30, rules.StartIntegrity);
            Assert.AreEqual(100, rules.TraceMax);
            Assert.AreEqual(5, rules.BaseEndTurnTrace);
            Assert.AreEqual(3, rules.TurnBandwidth);
            Assert.AreEqual(6, rules.BandwidthCap);
            Assert.AreEqual(5, rules.DrawPerTurn);
            Assert.AreEqual(7, rules.HandCap);
            Assert.AreEqual(4, rules.RewardHeal);
            Assert.AreEqual(3, rules.RewardChoiceCount);
        }

        [Test]
        public void SignalSpike_HasCostDamageAndTrace()
        {
            CardDef card = ContentLoader.Load(RealText()).Cards["card.signal_spike"];
            Assert.AreEqual(1, card.Cost);
            Assert.AreEqual(1, card.Effects.Count);
            Assert.AreEqual(EffectKind.Damage, card.Effects[0].Kind);
            Assert.AreEqual(6, card.Effects[0].Amount);
            Assert.AreEqual(9, card.TraceDelta);
        }

        [Test]
        public void PhaseCut_HasDirectDamage()
        {
            CardDef card = ContentLoader.Load(RealText()).Cards["card.phase_cut"];
            Assert.AreEqual(EffectKind.DirectDamage, card.Effects[0].Kind);
            Assert.AreEqual(8, card.Effects[0].Amount);
        }

        [Test]
        public void Loader_UnknownEffectKind_NamesFieldPath()
        {
            string text = ReplaceFirst(RealText(), "\"kind\": \"damage\"", "\"kind\": \"explode\"");
            ContentException ex = Assert.Throws<ContentException>(() => ContentLoader.Load(text));
            StringAssert.Contains("cards[0].effects[0].kind", ex.Message);
        }

        [Test]
        public void Loader_DuplicateCardId_NamesFieldPath()
        {
            string text = ReplaceFirst(RealText(), "\"id\": \"card.mirror_shell\"", "\"id\": \"card.signal_spike\"");
            ContentException ex = Assert.Throws<ContentException>(() => ContentLoader.Load(text));
            StringAssert.Contains("cards[1].id", ex.Message);
        }

        [Test]
        public void Loader_MissingCost_NamesFieldPath()
        {
            string text = ReplaceFirst(RealText(), "\"cost\": 1,", "");
            ContentException ex = Assert.Throws<ContentException>(() => ContentLoader.Load(text));
            StringAssert.Contains("cards[0].cost", ex.Message);
        }

        [Test]
        public void Validator_NodePointingToMissingEnemy_ReportsProblem()
        {
            string text = ReplaceFirst(RealText(), "\"enemy\": \"enemy.mirror_daemon\"", "\"enemy\": \"enemy.nope\"");
            ContentDb db = ContentLoader.Load(text);
            Assert.IsTrue(ContentValidator.Validate(db).Count >= 1);
        }

        [Test]
        public void Validator_RewardPoolSmallerThanChoiceCount_ReportsProblem()
        {
            string text = ReplaceFirst(RealText(), "\"rewardChoiceCount\": 3", "\"rewardChoiceCount\": 7");
            ContentDb db = ContentLoader.Load(text);
            Assert.IsTrue(ContentValidator.Validate(db).Count >= 1);
        }
    }
}
