using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Traceback.Core;

namespace Traceback.Tests
{
    [TestFixture]
    public class CombatTests
    {
        [Test]
        public void NormalDamage_ShieldAbsorbsFirst()
        {
            ContentDb db = LoadDb();
            RunState run = BuildRun(db, "node.relay_gate", new[] { "card.signal_spike" }, new[] { 1 }, new int[0], new int[0]);
            run.Combat.EnemyShield = 5;
            run.Combat.EnemyIntegrity = 26;
            var events = new List<GameEvent>();

            CombatOutcome outcome = CombatRules.PlayCard(db, run, new DeterministicRng(1), 1, events);

            Assert.AreEqual(CombatOutcome.Continue, outcome);
            Assert.AreEqual(0, run.Combat.EnemyShield);
            Assert.AreEqual(25, run.Combat.EnemyIntegrity);
            AssertEvents(events,
                "CardPlayed|card.signal_spike|1|1",
                "ShieldAbsorbed|enemy|5|0",
                "DamageDealt|enemy|1|25",
                "TraceChanged|card|9|9");
        }

        [Test]
        public void DirectDamage_IgnoresEnemyShield()
        {
            ContentDb db = LoadDb();
            RunState run = BuildRun(db, "node.relay_gate", new[] { "card.phase_cut" }, new[] { 1 }, new int[0], new int[0]);
            run.Combat.EnemyShield = 10;
            run.Combat.EnemyIntegrity = 26;
            var events = new List<GameEvent>();

            CombatRules.PlayCard(db, run, new DeterministicRng(1), 1, events);

            Assert.AreEqual(10, run.Combat.EnemyShield);
            Assert.AreEqual(18, run.Combat.EnemyIntegrity);
            Assert.IsTrue(Contains(events, EventKind.DamageDealt, "enemy", 8, 18));
            Assert.AreEqual(-1, IndexOf(events, EventKind.ShieldAbsorbed, "enemy"));
        }

        [Test]
        public void PlayerShield_SurvivesEnemyAction_ThenClearedAtTurnStart()
        {
            ContentDb db = LoadDb();
            RunState run = BuildRun(db, "node.relay_gate", new string[] { }, new int[0], new int[0], new int[0]);
            run.Combat.PlayerShield = 10;
            run.Combat.IntentIndex = 0;
            var events = new List<GameEvent>();

            CombatRules.EndTurn(db, run, new DeterministicRng(1), events);

            Assert.AreEqual(30, run.PlayerIntegrity);
            Assert.IsTrue(Contains(events, EventKind.ShieldAbsorbed, "player", 6, 4));
            int cleared = IndexOf(events, EventKind.ShieldCleared, "player");
            int turnStarted = IndexOf(events, EventKind.TurnStarted, "player");
            Assert.GreaterOrEqual(cleared, 0);
            Assert.Less(cleared, turnStarted);
            Assert.AreEqual(0, run.Combat.PlayerShield);
        }

        [Test]
        public void EnemyShield_ClearedBeforeIntentExecutes()
        {
            ContentDb db = LoadDb();
            RunState run = BuildRun(db, "node.glass_archive", new string[] { }, new int[0], new int[0], new int[0]);
            run.Combat.EnemyShield = 5;
            run.Combat.IntentIndex = 0;
            var events = new List<GameEvent>();

            CombatRules.EndTurn(db, run, new DeterministicRng(1), events);

            int cleared = IndexOf(events, EventKind.ShieldCleared, "enemy");
            int executed = IndexOf(events, EventKind.IntentExecuted, "shield");
            Assert.GreaterOrEqual(cleared, 0);
            Assert.Less(cleared, executed);
            Assert.IsTrue(Contains(events, EventKind.ShieldCleared, "enemy", 5, 0));
            Assert.AreEqual(7, run.Combat.EnemyShield);
        }

        [Test]
        public void Draw_HandOfSevenDrawsNothing()
        {
            ContentDb db = LoadDb();
            RunState run = BuildRun(db, "node.relay_gate",
                new[] { "card.signal_spike", "card.signal_spike", "card.signal_spike", "card.signal_spike",
                        "card.signal_spike", "card.signal_spike", "card.signal_spike", "card.signal_spike", "card.signal_spike" },
                new[] { 1, 2, 3, 4, 5, 6, 7 }, new[] { 8, 9 }, new int[0]);
            var events = new List<GameEvent>();

            CombatRules.Draw(db, run, new DeterministicRng(1), 5, events);

            Assert.AreEqual(7, run.Combat.Hand.Count);
            Assert.AreEqual(2, run.Combat.DrawPile.Count);
            Assert.AreEqual(-1, IndexOf(events, EventKind.CardsDrawn, "player"));
        }

        [Test]
        public void Draw_EmptyDrawPile_ReshufflesDiscard()
        {
            ContentDb db = LoadDb();
            RunState run = BuildRun(db, "node.relay_gate",
                new[] { "card.signal_spike", "card.signal_spike", "card.signal_spike" },
                new int[0], new int[0], new[] { 1, 2, 3 });
            var events = new List<GameEvent>();

            CombatRules.Draw(db, run, new DeterministicRng(5), 2, events);

            Assert.GreaterOrEqual(IndexOf(events, EventKind.Reshuffled, "player"), 0);
            Assert.AreEqual(2, run.Combat.Hand.Count);
            Assert.AreEqual(1, run.Combat.DrawPile.Count);
            Assert.AreEqual(0, run.Combat.DiscardPile.Count);
        }

        [Test]
        public void Draw_ExhaustedPiles_StopWithoutError()
        {
            ContentDb db = LoadDb();
            RunState run = BuildRun(db, "node.relay_gate", new[] { "card.signal_spike" }, new int[0], new[] { 1 }, new int[0]);
            var events = new List<GameEvent>();

            CombatRules.Draw(db, run, new DeterministicRng(1), 5, events);

            CollectionAssert.AreEqual(new[] { 1 }, run.Combat.Hand);
            Assert.AreEqual(0, run.Combat.DrawPile.Count);
            Assert.IsTrue(Contains(events, EventKind.CardsDrawn, "player", 1, 1));
        }

        [Test]
        public void ResolvingCard_WithNothingToDraw_GoesToDiscardWithoutDrawEvent()
        {
            ContentDb db = LoadDb();
            RunState run = BuildRun(db, "node.relay_gate", new[] { "card.cold_cache" }, new[] { 1 }, new int[0], new int[0]);
            var events = new List<GameEvent>();

            CombatRules.PlayCard(db, run, new DeterministicRng(1), 1, events);

            Assert.AreEqual(0, run.Combat.Hand.Count);
            CollectionAssert.AreEqual(new[] { 1 }, run.Combat.DiscardPile);
            Assert.AreEqual(-1, IndexOf(events, EventKind.CardsDrawn, "player"));
        }

        [Test]
        public void EchoBuffer_DrawDoesNotReturnItself()
        {
            ContentDb db = LoadDb();
            RunState run = BuildRun(db, "node.relay_gate", new[] { "card.echo_buffer", "card.mirror_shell" },
                new[] { 1 }, new int[0], new[] { 2 });
            var events = new List<GameEvent>();

            CombatRules.PlayCard(db, run, new DeterministicRng(1), 1, events);

            CollectionAssert.AreEqual(new[] { 2 }, run.Combat.Hand);
            CollectionAssert.AreEqual(new[] { 1 }, run.Combat.DiscardPile);
            Assert.AreEqual(4, run.Combat.PlayerShield);
        }

        [Test]
        public void CoolingCycle_TraceClampsAtZero()
        {
            ContentDb db = LoadDb();
            RunState run = BuildRun(db, "node.relay_gate", new[] { "card.cooling_cycle" }, new[] { 1 }, new int[0], new int[0]);
            run.Combat.Trace = 3;
            var events = new List<GameEvent>();

            CombatOutcome outcome = CombatRules.PlayCard(db, run, new DeterministicRng(1), 1, events);

            Assert.AreEqual(CombatOutcome.Continue, outcome);
            Assert.AreEqual(0, run.Combat.Trace);
            Assert.IsTrue(Contains(events, EventKind.TraceChanged, "card", -3, 0));
        }

        [Test]
        public void SignalSpike_AtTrace91_LocksDownWithoutEnemyDefeated()
        {
            ContentDb db = LoadDb();
            RunState run = BuildRun(db, "node.relay_gate", new[] { "card.signal_spike" }, new[] { 1 }, new int[0], new int[0]);
            run.Combat.Trace = 91;
            run.Combat.EnemyIntegrity = 6;
            run.Combat.EnemyShield = 0;
            var events = new List<GameEvent>();

            CombatOutcome outcome = CombatRules.PlayCard(db, run, new DeterministicRng(1), 1, events);

            Assert.AreEqual(CombatOutcome.Lockdown, outcome);
            Assert.AreEqual(100, run.Combat.Trace);
            Assert.AreEqual(-1, IndexOf(events, EventKind.EnemyDefeated, "enemy.gatekeeper"));
            Assert.GreaterOrEqual(IndexOf(events, EventKind.Lockdown, "player"), 0);
        }

        [Test]
        public void CurrentIntent_IsTheIntentExecuted()
        {
            ContentDb db = LoadDb();
            RunState run = BuildRun(db, "node.relay_gate", new string[] { }, new int[0], new int[0], new int[0]);
            run.Combat.IntentIndex = 0;

            IntentDef shown = CombatRules.CurrentIntent(db, run);
            Assert.AreEqual(IntentKind.Attack, shown.Kind);
            Assert.AreEqual(6, shown.Amount);

            var events = new List<GameEvent>();
            CombatRules.EndTurn(db, run, new DeterministicRng(1), events);

            Assert.IsTrue(Contains(events, EventKind.IntentExecuted, "attack", 6, 0));
        }

        [Test]
        public void IntentTrace_PrecedesBaseTrace()
        {
            ContentDb db = LoadDb();
            RunState run = BuildRun(db, "node.relay_gate", new string[] { }, new int[0], new int[0], new int[0]);
            run.Combat.IntentIndex = 1;
            var events = new List<GameEvent>();

            CombatOutcome outcome = CombatRules.EndTurn(db, run, new DeterministicRng(1), events);

            Assert.AreEqual(CombatOutcome.Continue, outcome);
            int intentTrace = IndexOf(events, EventKind.TraceChanged, "intent");
            int baseTrace = IndexOf(events, EventKind.TraceChanged, "base");
            Assert.GreaterOrEqual(intentTrace, 0);
            Assert.Less(intentTrace, baseTrace);
            Assert.IsTrue(Contains(events, EventKind.TraceChanged, "intent", 9, 9));
            Assert.IsTrue(Contains(events, EventKind.TraceChanged, "base", 5, 14));
        }

        [Test]
        public void LethalEnemyAttack_PlayerDefeated_NoBaseTrace()
        {
            ContentDb db = LoadDb();
            RunState run = BuildRun(db, "node.relay_gate", new string[] { }, new int[0], new int[0], new int[0]);
            run.PlayerIntegrity = 5;
            run.Combat.IntentIndex = 0;
            var events = new List<GameEvent>();

            CombatOutcome outcome = CombatRules.EndTurn(db, run, new DeterministicRng(1), events);

            Assert.AreEqual(CombatOutcome.PlayerDefeated, outcome);
            Assert.AreEqual(0, run.PlayerIntegrity);
            Assert.GreaterOrEqual(IndexOf(events, EventKind.PlayerDefeated, "player"), 0);
            Assert.AreEqual(-1, IndexOf(events, EventKind.TraceChanged, "base"));
        }

        [Test]
        public void IntentLockdown_AtTrace95_NoBaseTrace()
        {
            ContentDb db = LoadDb();
            RunState run = BuildRun(db, "node.relay_gate", new string[] { }, new int[0], new int[0], new int[0]);
            run.Combat.Trace = 95;
            run.Combat.IntentIndex = 1;
            var events = new List<GameEvent>();

            CombatOutcome outcome = CombatRules.EndTurn(db, run, new DeterministicRng(1), events);

            Assert.AreEqual(CombatOutcome.Lockdown, outcome);
            Assert.AreEqual(100, run.Combat.Trace);
            Assert.AreEqual(-1, IndexOf(events, EventKind.TraceChanged, "base"));
        }

        [Test]
        public void Overclock_BandwidthCapped()
        {
            ContentDb db = LoadDb();
            RunState full = BuildRun(db, "node.relay_gate", new[] { "card.overclock" }, new[] { 1 }, new int[0], new int[0]);
            full.Combat.Bandwidth = 6;
            var fullEvents = new List<GameEvent>();
            CombatRules.PlayCard(db, full, new DeterministicRng(1), 1, fullEvents);
            Assert.AreEqual(6, full.Combat.Bandwidth);
            Assert.IsTrue(Contains(fullEvents, EventKind.BandwidthGained, "player", 0, 6));

            RunState low = BuildRun(db, "node.relay_gate", new[] { "card.overclock" }, new[] { 1 }, new int[0], new int[0]);
            low.Combat.Bandwidth = 2;
            var lowEvents = new List<GameEvent>();
            CombatRules.PlayCard(db, low, new DeterministicRng(1), 1, lowEvents);
            Assert.AreEqual(3, low.Combat.Bandwidth);
            Assert.IsTrue(Contains(lowEvents, EventKind.BandwidthGained, "player", 1, 3));
        }

        [Test]
        public void Preview_DoesNotMutateOrUseRng()
        {
            ContentDb db = LoadDb();
            RunState run = BuildRun(db, "node.relay_gate",
                new[] { "card.signal_spike", "card.pulse_burst" }, new[] { 1, 2 }, new[] { 3 }, new int[0]);
            run.Combat.Trace = 91;
            var rng = new DeterministicRng(99);
            run.RngState = rng.State;
            ulong before = rng.State;
            List<int> handBefore = new List<int>(run.Combat.Hand);

            CardPreview preview = CombatRules.Preview(db, run, 1);

            Assert.AreEqual(before, rng.State);
            Assert.AreEqual(before, run.RngState);
            CollectionAssert.AreEqual(handBefore, run.Combat.Hand);
            CollectionAssert.AreEqual(new[] { 3 }, run.Combat.DrawPile);
            Assert.AreEqual(91, run.Combat.Trace);
            Assert.IsTrue(preview.Playable);
            Assert.IsTrue(preview.WouldLockdown);
            Assert.AreEqual(100, preview.TraceAfter);
        }

        [Test]
        public void Preview_UnaffordableCard_ReportsInsufficientBandwidth()
        {
            ContentDb db = LoadDb();
            RunState run = BuildRun(db, "node.relay_gate", new[] { "card.pulse_burst" }, new[] { 1 }, new int[0], new int[0]);
            run.Combat.Bandwidth = 1;

            CardPreview preview = CombatRules.Preview(db, run, 1);

            Assert.IsFalse(preview.Playable);
            Assert.AreEqual(ErrorCode.InsufficientBandwidth, preview.Error);
            Assert.AreEqual(2, preview.Cost);
            Assert.AreEqual(18, preview.TraceAfter - preview.TraceBefore);
        }

        [Test]
        public void StartCombat_SameSeed_SameDrawPileAndHand()
        {
            ContentDb db = LoadDb();
            RunState first = NewRunWithStarterDeck(db);
            RunState second = NewRunWithStarterDeck(db);

            CombatRules.StartCombat(db, first, new DeterministicRng(42), "node.relay_gate", new List<GameEvent>());
            CombatRules.StartCombat(db, second, new DeterministicRng(42), "node.relay_gate", new List<GameEvent>());

            CollectionAssert.AreEqual(first.Combat.DrawPile, second.Combat.DrawPile);
            CollectionAssert.AreEqual(first.Combat.Hand, second.Combat.Hand);
            Assert.AreEqual(5, first.Combat.Hand.Count);
            Assert.AreEqual(1, first.Combat.Turn);
            Assert.AreEqual(3, first.Combat.Bandwidth);
        }

        private static ContentDb LoadDb()
        {
            return ContentLoader.Load(File.ReadAllText(TestPaths.ContentFile("traceback_content.json")));
        }

        private static RunState NewRunWithStarterDeck(ContentDb db)
        {
            var run = new RunState
            {
                SchemaVersion = CoreInfo.SaveSchemaVersion,
                Revision = 1,
                Phase = RunPhase.Map,
                PlayerIntegrity = db.Rules.StartIntegrity,
                PlayerMaxIntegrity = db.Rules.StartIntegrity
            };
            int id = 1;
            foreach (string template in db.StarterDeck)
            {
                run.Deck.Add(new CardInstance(id, template));
                id++;
            }

            run.NextInstanceId = id;
            return run;
        }

        // Instance ids are 1..N in deck order. Piles are given as instance ids.
        private static RunState BuildRun(ContentDb db, string nodeId, string[] deckTemplates, int[] hand, int[] draw, int[] discard)
        {
            var run = new RunState
            {
                SchemaVersion = CoreInfo.SaveSchemaVersion,
                Revision = 1,
                Seed = 1,
                RngState = 1,
                Phase = RunPhase.Combat,
                PlayerIntegrity = db.Rules.StartIntegrity,
                PlayerMaxIntegrity = db.Rules.StartIntegrity,
                CurrentNodeId = nodeId,
                NextInstanceId = deckTemplates.Length + 1
            };
            for (int i = 0; i < deckTemplates.Length; i++)
            {
                run.Deck.Add(new CardInstance(i + 1, deckTemplates[i]));
            }

            EnemyDef enemy = db.Enemies[db.Nodes[nodeId].EnemyId];
            run.Combat = new CombatState
            {
                NodeId = nodeId,
                EnemyId = enemy.Id,
                EnemyIntegrity = enemy.MaxIntegrity,
                EnemyMaxIntegrity = enemy.MaxIntegrity,
                Bandwidth = db.Rules.TurnBandwidth,
                Turn = 1
            };
            run.Combat.Hand.AddRange(hand);
            run.Combat.DrawPile.AddRange(draw);
            run.Combat.DiscardPile.AddRange(discard);
            return run;
        }

        private static void AssertEvents(List<GameEvent> events, params string[] expected)
        {
            var actual = new List<string>();
            foreach (GameEvent e in events)
            {
                actual.Add(e.ToString());
            }

            CollectionAssert.AreEqual(expected, actual);
        }

        private static int IndexOf(List<GameEvent> events, EventKind kind, string subject)
        {
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i].Kind == kind && events[i].Subject == subject)
                {
                    return i;
                }
            }

            return -1;
        }

        private static bool Contains(List<GameEvent> events, EventKind kind, string subject, int amount, int value)
        {
            foreach (GameEvent e in events)
            {
                if (e.Kind == kind && e.Subject == subject && e.Amount == amount && e.Value == value)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
