using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Traceback.Core;

namespace Traceback.Tests
{
    [TestFixture]
    public class RunTests
    {
        [Test]
        public void StartRun_CreatesMapStateWithStarterDeck()
        {
            ContentDb db = LoadDb();

            CommandResult result = RunEngine.StartRun(db, 42UL);

            Assert.IsTrue(result.Ok);
            RunState state = result.State;
            Assert.AreEqual(1, state.Revision);
            Assert.AreEqual(42UL, state.Seed);
            Assert.AreEqual(RunPhase.Map, state.Phase);
            Assert.AreEqual(30, state.PlayerIntegrity);
            Assert.AreEqual(30, state.PlayerMaxIntegrity);
            Assert.AreEqual(10, state.Deck.Count);
            for (int i = 0; i < 10; i++)
            {
                Assert.AreEqual(i + 1, state.Deck[i].InstanceId);
                Assert.AreEqual(db.StarterDeck[i], state.Deck[i].TemplateId);
            }

            Assert.AreEqual(11, state.NextInstanceId);
            Assert.AreEqual(1, result.Events.Count);
            Assert.AreEqual("RunStarted|run|0|0", result.Events[0].ToString());

            foreach (string nodeId in db.NodeOrder)
            {
                NodeStatus expected = nodeId == "node.relay_gate" ? NodeStatus.Available : NodeStatus.Locked;
                Assert.AreEqual(expected, RunEngine.GetNodeStatus(db, state, nodeId), nodeId);
            }

            CollectionAssert.AreEqual(new[] { "node.relay_gate" }, new List<string>(RunEngine.AvailableNodes(db, state)));
        }

        [Test]
        public void CardValidation_LegalPlayResolvesOnce()
        {
            ContentDb db = LoadDb();
            RunState state = Succeeded(RunEngine.Execute(db, Started(db, 7UL), new SelectNode(1, "node.relay_gate")));
            int spike = FindInstance(state, "card.signal_spike");
            PutInHand(state, spike);

            CommandResult result = RunEngine.Execute(db, state, new PlayCard(state.Revision, spike));

            Assert.IsTrue(result.Ok);
            Assert.AreEqual(3, result.State.Revision);
            Assert.IsFalse(result.State.Combat.Hand.Contains(spike));
            Assert.IsTrue(result.State.Combat.DiscardPile.Contains(spike));
        }

        [Test]
        public void CardValidation_RejectionsReturnSameStateWithoutEvents()
        {
            ContentDb db = LoadDb();
            RunState state = Succeeded(RunEngine.Execute(db, Started(db, 7UL), new SelectNode(1, "node.relay_gate")));
            int spike = FindInstance(state, "card.signal_spike");
            PutInHand(state, spike);
            RunState afterPlay = Succeeded(RunEngine.Execute(db, state, new PlayCard(2, spike)));
            ulong rng = afterPlay.RngState;

            CommandResult stale = RunEngine.Execute(db, afterPlay, new PlayCard(2, spike));
            AssertRejected(stale, afterPlay, rng, 3, ErrorCode.StaleRevision);

            CommandResult discarded = RunEngine.Execute(db, afterPlay, new PlayCard(3, spike));
            AssertRejected(discarded, afterPlay, rng, 3, ErrorCode.CardNotInHand);

            int pulse = FindInstance(afterPlay, "card.pulse_burst");
            PutInHand(afterPlay, pulse);
            afterPlay.Combat.Bandwidth = 1;
            CommandResult unaffordable = RunEngine.Execute(db, afterPlay, new PlayCard(3, pulse));
            AssertRejected(unaffordable, afterPlay, rng, 3, ErrorCode.InsufficientBandwidth);

            CommandResult unknown = RunEngine.Execute(db, afterPlay, new PlayCard(3, 999));
            AssertRejected(unknown, afterPlay, rng, 3, ErrorCode.CardNotInHand);
        }

        [Test]
        public void DoubleEndTurn_SecondIsStale()
        {
            ContentDb db = LoadDb();
            RunState state = Succeeded(RunEngine.Execute(db, Started(db, 3UL), new SelectNode(1, "node.relay_gate")));

            RunState once = Succeeded(RunEngine.Execute(db, state, new EndTurn(2)));
            CommandResult twice = RunEngine.Execute(db, once, new EndTurn(2));

            Assert.AreEqual(3, once.Revision);
            Assert.AreEqual(ErrorCode.StaleRevision, twice.Error);
        }

        [Test]
        public void Branches_ChoosingOneLocksTheOther_GlassArchive()
        {
            ContentDb db = LoadDb();
            RunState state = AfterRelayGateAndReward(db, 11UL);
            state = Succeeded(RunEngine.Execute(db, state, new ChooseReward(state.Revision, 0)));
            Assert.AreEqual(NodeStatus.Available, RunEngine.GetNodeStatus(db, state, "node.glass_archive"));
            Assert.AreEqual(NodeStatus.Available, RunEngine.GetNodeStatus(db, state, "node.signal_vault"));

            state = Succeeded(RunEngine.Execute(db, state, new SelectNode(state.Revision, "node.glass_archive")));
            Assert.AreEqual(NodeStatus.Locked, RunEngine.GetNodeStatus(db, state, "node.signal_vault"), "locked as soon as the branch is entered");
            state = Succeeded(WinCurrentCombat(db, state));
            state = Succeeded(RunEngine.Execute(db, state, new SkipReward(state.Revision)));

            Assert.AreEqual(NodeStatus.Locked, RunEngine.GetNodeStatus(db, state, "node.signal_vault"));
            Assert.AreEqual(NodeStatus.Available, RunEngine.GetNodeStatus(db, state, "node.mainframe"));
            CommandResult rejected = RunEngine.Execute(db, state, new SelectNode(state.Revision, "node.signal_vault"));
            Assert.AreEqual(ErrorCode.NodeUnavailable, rejected.Error);
        }

        [Test]
        public void Branches_ChoosingOneLocksTheOther_SignalVault()
        {
            ContentDb db = LoadDb();
            RunState state = AfterRelayGateAndReward(db, 11UL);
            state = Succeeded(RunEngine.Execute(db, state, new ChooseReward(state.Revision, 0)));

            state = Succeeded(RunEngine.Execute(db, state, new SelectNode(state.Revision, "node.signal_vault")));
            state = Succeeded(WinCurrentCombat(db, state));
            state = Succeeded(RunEngine.Execute(db, state, new SkipReward(state.Revision)));

            Assert.AreEqual(NodeStatus.Locked, RunEngine.GetNodeStatus(db, state, "node.glass_archive"));
            CommandResult rejected = RunEngine.Execute(db, state, new SelectNode(state.Revision, "node.glass_archive"));
            Assert.AreEqual(ErrorCode.NodeUnavailable, rejected.Error);
        }

        [Test]
        public void Rewards_OfferThreeDistinctIdsFromPool_SameSeedSameOrder()
        {
            ContentDb db = LoadDb();
            RunState first = AfterRelayGateAndReward(db, 99UL);
            RunState second = AfterRelayGateAndReward(db, 99UL);

            Assert.AreEqual(RunPhase.Reward, first.Phase);
            Assert.AreEqual(3, first.PendingRewards.Count);
            Assert.AreNotEqual(first.PendingRewards[0], first.PendingRewards[1]);
            Assert.AreNotEqual(first.PendingRewards[0], first.PendingRewards[2]);
            Assert.AreNotEqual(first.PendingRewards[1], first.PendingRewards[2]);
            foreach (string id in first.PendingRewards)
            {
                Assert.IsTrue(new List<string>(db.RewardPool).Contains(id));
            }

            CollectionAssert.AreEqual(first.PendingRewards, second.PendingRewards);
        }

        [Test]
        public void Rewards_RewardOfferedEventsInOrder()
        {
            ContentDb db = LoadDb();
            CommandResult win = WinCurrentCombat(db, Succeeded(RunEngine.Execute(db, Started(db, 99UL), new SelectNode(1, "node.relay_gate"))));
            Assert.IsTrue(win.Ok);

            var offered = new List<string>();
            foreach (GameEvent e in win.Events)
            {
                if (e.Kind == EventKind.RewardOffered)
                {
                    offered.Add(e.ToString());
                }
            }

            Assert.AreEqual(3, offered.Count);
            for (int i = 0; i < 3; i++)
            {
                Assert.AreEqual("RewardOffered|" + win.State.PendingRewards[i] + "|" + i + "|0", offered[i]);
            }
        }

        [Test]
        public void Rewards_ChooseAddsCardAndHealsCapped()
        {
            ContentDb db = LoadDb();
            RunState state = AfterRelayGateAndReward(db, 5UL);
            state.PlayerIntegrity = 20;

            CommandResult result = RunEngine.Execute(db, state, new ChooseReward(state.Revision, 1));

            Assert.IsTrue(result.Ok);
            RunState next = result.State;
            Assert.AreEqual(11, next.Deck[next.Deck.Count - 1].InstanceId);
            Assert.AreEqual(11, next.Deck.Count);
            Assert.AreEqual(12, next.NextInstanceId);
            Assert.AreEqual(24, next.PlayerIntegrity);
            Assert.AreEqual(RunPhase.Map, next.Phase);
            Assert.AreEqual(0, next.PendingRewards.Count);
            Assert.IsTrue(ContainsEvent(result.Events, EventKind.Healed, "player", 4, 24));

            RunState high = AfterRelayGateAndReward(db, 5UL);
            high.PlayerIntegrity = 28;
            RunState capped = Succeeded(RunEngine.Execute(db, high, new ChooseReward(high.Revision, 0)));
            Assert.AreEqual(30, capped.PlayerIntegrity);
        }

        [Test]
        public void Rewards_SkipAddsNoCardAndHeals()
        {
            ContentDb db = LoadDb();
            RunState state = AfterRelayGateAndReward(db, 5UL);
            state.PlayerIntegrity = 20;

            CommandResult result = RunEngine.Execute(db, state, new SkipReward(state.Revision));

            Assert.IsTrue(result.Ok);
            Assert.AreEqual(10, result.State.Deck.Count);
            Assert.AreEqual(24, result.State.PlayerIntegrity);
            Assert.AreEqual(RunPhase.Map, result.State.Phase);
            Assert.IsTrue(ContainsEvent(result.Events, EventKind.RewardSkipped, "run", 0, 0));

            RunState high = AfterRelayGateAndReward(db, 5UL);
            high.PlayerIntegrity = 28;
            RunState capped = Succeeded(RunEngine.Execute(db, high, new SkipReward(high.Revision)));
            Assert.AreEqual(30, capped.PlayerIntegrity);
        }

        [Test]
        public void Rewards_InvalidIndexRejected()
        {
            ContentDb db = LoadDb();
            RunState state = AfterRelayGateAndReward(db, 5UL);
            ulong rng = state.RngState;

            CommandResult result = RunEngine.Execute(db, state, new ChooseReward(state.Revision, 3));

            AssertRejected(result, state, rng, state.Revision, ErrorCode.InvalidRewardIndex);
        }

        [Test]
        public void BossVictory_GoesStraightToVictory()
        {
            ContentDb db = LoadDb();
            RunState state = AfterRelayGateAndReward(db, 21UL);
            state = Succeeded(RunEngine.Execute(db, state, new ChooseReward(state.Revision, 0)));
            state = Succeeded(RunEngine.Execute(db, state, new SelectNode(state.Revision, "node.glass_archive")));
            state = Succeeded(WinCurrentCombat(db, state));
            state = Succeeded(RunEngine.Execute(db, state, new SkipReward(state.Revision)));
            state = Succeeded(RunEngine.Execute(db, state, new SelectNode(state.Revision, "node.mainframe")));

            CommandResult win = WinCurrentCombat(db, state);

            Assert.IsTrue(win.Ok);
            Assert.AreEqual(RunPhase.Victory, win.State.Phase);
            Assert.IsNull(win.State.Combat);
            Assert.IsTrue(ContainsEvent(win.Events, EventKind.RunWon, "run", 0, 0));
            Assert.IsFalse(HasKind(win.Events, EventKind.RewardOffered));
            Assert.IsTrue(win.State.CompletedNodeIds.Contains("node.mainframe"));

            CommandResult later = RunEngine.Execute(db, win.State, new EndTurn(win.State.Revision));
            Assert.AreEqual(ErrorCode.RunFinished, later.Error);
        }

        [Test]
        public void LockdownDefeat_SetsReasonAndFinishesRun()
        {
            ContentDb db = LoadDb();
            RunState state = Succeeded(RunEngine.Execute(db, Started(db, 8UL), new SelectNode(1, "node.relay_gate")));
            state.Combat.Trace = 91;
            int spike = FindInstance(state, "card.signal_spike");
            PutInHand(state, spike);

            CommandResult result = RunEngine.Execute(db, state, new PlayCard(state.Revision, spike));

            Assert.IsTrue(result.Ok);
            Assert.AreEqual(RunPhase.Defeat, result.State.Phase);
            Assert.AreEqual(DefeatReason.Lockdown, result.State.DefeatReason);
            Assert.IsTrue(HasKind(result.Events, EventKind.Lockdown));

            Assert.AreEqual(ErrorCode.RunFinished, RunEngine.Execute(db, result.State, new PlayCard(result.State.Revision, spike)).Error);
            Assert.AreEqual(ErrorCode.RunFinished, RunEngine.Execute(db, result.State, new EndTurn(result.State.Revision)).Error);
        }

        [Test]
        public void Determinism_SameSeedSameCommandsSameResult()
        {
            ContentDb db = LoadDb();
            RunState a = PlayFixedSequence(db, 123UL, out List<string> eventsA);
            RunState b = PlayFixedSequence(db, 123UL, out List<string> eventsB);

            CollectionAssert.AreEqual(eventsA, eventsB);
            CollectionAssert.AreEqual(a.Combat.DrawPile, b.Combat.DrawPile);
            CollectionAssert.AreEqual(a.Combat.Hand, b.Combat.Hand);
            CollectionAssert.AreEqual(a.Combat.DiscardPile, b.Combat.DiscardPile);
            Assert.AreEqual(a.Combat.Trace, b.Combat.Trace);
            Assert.AreEqual(a.RngState, b.RngState);
            Assert.AreEqual(a.PlayerIntegrity, b.PlayerIntegrity);
        }

        [Test]
        public void MarkTutorialSeen_SecondCallRejected()
        {
            ContentDb db = LoadDb();
            RunState state = Started(db, 2UL);

            RunState seen = Succeeded(RunEngine.Execute(db, state, new MarkTutorialSeen(1)));
            CommandResult again = RunEngine.Execute(db, seen, new MarkTutorialSeen(seen.Revision));

            Assert.IsTrue(seen.TutorialSeen);
            Assert.AreEqual(ErrorCode.WrongPhase, again.Error);
        }

        [Test]
        public void Preview_NoActiveCombatOutsideCombat()
        {
            ContentDb db = LoadDb();
            RunState state = Started(db, 2UL);

            CardPreview preview = RunEngine.Preview(db, state, 1);

            Assert.IsFalse(preview.Playable);
            Assert.AreEqual(ErrorCode.NoActiveCombat, preview.Error);
        }

        private static ContentDb LoadDb()
        {
            return ContentLoader.Load(File.ReadAllText(TestPaths.ContentFile("traceback_content.json")));
        }

        private static RunState Started(ContentDb db, ulong seed)
        {
            return Succeeded(RunEngine.StartRun(db, seed));
        }

        private static RunState Succeeded(CommandResult result)
        {
            Assert.IsTrue(result.Ok, "Expected success but got " + result.Error);
            return result.State;
        }

        // Wins the relay gate fight and chooses nothing: returns the state in Reward phase.
        private static RunState AfterRelayGateAndReward(ContentDb db, ulong seed)
        {
            RunState state = Started(db, seed);
            state = Succeeded(RunEngine.Execute(db, state, new SelectNode(state.Revision, "node.relay_gate")));
            return Succeeded(WinCurrentCombat(db, state));
        }

        // Makes the enemy nearly dead, moves a Signal Spike into hand and plays it.
        private static CommandResult WinCurrentCombat(ContentDb db, RunState state)
        {
            state.Combat.EnemyIntegrity = 1;
            state.Combat.EnemyShield = 0;
            int spike = FindInstance(state, "card.signal_spike");
            PutInHand(state, spike);
            return RunEngine.Execute(db, state, new PlayCard(state.Revision, spike));
        }

        private static RunState PlayFixedSequence(ContentDb db, ulong seed, out List<string> events)
        {
            events = new List<string>();
            RunState state = Started(db, seed);
            events.Add("start " + state.Revision);

            state = Succeeded(RunEngine.Execute(db, state, new SelectNode(state.Revision, "node.relay_gate")));
            Collect(events, state);
            for (int i = 0; i < 3; i++)
            {
                CommandResult result = RunEngine.Execute(db, state, new EndTurn(state.Revision));
                state = Succeeded(result);
                Collect(events, result);
            }

            return state;
        }

        private static void Collect(List<string> events, CommandResult result)
        {
            foreach (GameEvent e in result.Events)
            {
                events.Add(e.ToString());
            }
        }

        private static void Collect(List<string> events, RunState state)
        {
            events.Add("state " + state.Revision + " " + state.Phase);
        }

        private static void AssertRejected(CommandResult result, RunState original, ulong rngBefore, int revisionBefore, ErrorCode expected)
        {
            Assert.IsFalse(result.Ok);
            Assert.AreEqual(expected, result.Error);
            Assert.AreSame(original, result.State);
            Assert.AreEqual(rngBefore, result.State.RngState);
            Assert.AreEqual(revisionBefore, result.State.Revision);
            Assert.AreEqual(0, result.Events.Count);
        }

        private static int FindInstance(RunState state, string templateId)
        {
            foreach (CardInstance card in state.Deck)
            {
                if (card.TemplateId == templateId)
                {
                    return card.InstanceId;
                }
            }

            throw new System.InvalidOperationException("No instance of " + templateId);
        }

        // Moves the card out of the draw and discard piles and into the hand.
        private static void PutInHand(RunState state, int instanceId)
        {
            CombatState combat = state.Combat;
            combat.DrawPile.Remove(instanceId);
            combat.DiscardPile.Remove(instanceId);
            if (!combat.Hand.Contains(instanceId))
            {
                combat.Hand.Add(instanceId);
            }
        }

        private static bool HasKind(IReadOnlyList<GameEvent> events, EventKind kind)
        {
            foreach (GameEvent e in events)
            {
                if (e.Kind == kind)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool ContainsEvent(IReadOnlyList<GameEvent> events, EventKind kind, string subject, int amount, int value)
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
