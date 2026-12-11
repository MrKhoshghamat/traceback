using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Traceback.Core;

namespace Traceback.Tests
{
    // Full-run simulations driven by scripted policies. Every run is a pure function of
    // (seed, branch, policy): the only randomness is the seed handed to RunEngine.StartRun.
    [TestFixture]
    public class SimulationTests
    {
        private const int MaxCommands = 400;
        private const ulong FirstSeed = 1UL;
        private const ulong LastSeed = 500UL;

        private const string RelayGate = "node.relay_gate";
        private const string GlassArchive = "node.glass_archive";
        private const string SignalVault = "node.signal_vault";

        // Careful policy: a card is avoided when TraceAfter + intent trace + this margin reaches TraceMax.
        private const int CarefulTraceMargin = 5;

        // Careful policy scores. Higher wins; the first card in hand order wins ties.
        private const int LethalScore = 3000;
        private const int ShieldScore = 2000;
        private const int DamageScore = 1000;

        private enum Policy
        {
            Careful,
            Reckless
        }

        private sealed class RunReport
        {
            public ulong Seed;
            public string Branch;
            public Policy Policy;
            public bool Capped;
            public RunPhase Phase;
            public DefeatReason DefeatReason;
            public int RewardVisits;
            public int PlayerTurns;
            public ulong FinalRngState;
            public List<string> CompletedNodeIds = new List<string>();
            public IReadOnlyList<GameEvent> LastEvents = new List<GameEvent>();
            public List<string> Commands = new List<string>();
        }

        [TestCase(GlassArchive)]
        [TestCase(SignalVault)]
        public void CarefulPolicy_ReachesVictory_ForBranch(string branch)
        {
            ContentDb db = LoadDb();

            RunReport closest;
            RunReport win = FindFirstSeed(db, branch, Policy.Careful, r => !r.Capped && r.Phase == RunPhase.Victory, out closest);
            if (win == null)
            {
                Assert.Fail(string.Format(
                    "No Victory for {0} in seeds {1}..{2} with Careful. Best: seed {3}, phase {4}, DefeatReason {5}, completed {6}, player turns {7}, commands {8}, capped {9}.",
                    branch, FirstSeed, LastSeed, closest.Seed, closest.Phase, closest.DefeatReason,
                    closest.CompletedNodeIds.Count, closest.PlayerTurns, closest.Commands.Count, closest.Capped));
            }

            Assert.AreEqual(2, win.RewardVisits, "exactly two Reward phases");
            Assert.IsTrue(win.CompletedNodeIds.Contains(RelayGate), "relay_gate completed");
            Assert.IsTrue(win.CompletedNodeIds.Contains(branch), "branch combat completed");
            Assert.IsTrue(HasKind(win.LastEvents, EventKind.RunWon), "final event list contains RunWon");

            TestContext.WriteLine(string.Format(
                "Branch {0}: Victory at seed {1}, {2} commands, {3} player turns",
                branch, win.Seed, win.Commands.Count, win.PlayerTurns));

            if (branch == GlassArchive)
            {
                TestContext.WriteLine(string.Format(
                    "Full command list, branch {0}, seed {1} (Careful, {2} commands):",
                    branch, win.Seed, win.Commands.Count));
                for (int i = 0; i < win.Commands.Count; i++)
                {
                    TestContext.WriteLine(string.Format("{0,3}. {1}", i + 1, win.Commands[i]));
                }
            }
        }

        [TestCase(GlassArchive)]
        [TestCase(SignalVault)]
        public void CarefulVictory_IsDeterministic_ForBranch(string branch)
        {
            ContentDb db = LoadDb();

            RunReport closest;
            RunReport win = FindFirstSeed(db, branch, Policy.Careful, r => !r.Capped && r.Phase == RunPhase.Victory, out closest);
            if (win == null)
            {
                Assert.Fail(string.Format(
                    "No Victory for {0} in seeds {1}..{2} with Careful; determinism cannot be checked. Best: seed {3}, phase {4}, completed {5}.",
                    branch, FirstSeed, LastSeed, closest.Seed, closest.Phase, closest.CompletedNodeIds.Count));
            }

            RunReport rerun = PlayRun(db, win.Seed, branch, Policy.Careful);

            CollectionAssert.AreEqual(win.Commands, rerun.Commands, "command list");
            Assert.AreEqual(win.FinalRngState, rerun.FinalRngState, "final RngState");
            Assert.AreEqual(win.Phase, rerun.Phase);
        }

        [Test]
        public void RecklessPolicy_LosesToLockdown_OnGlassArchive()
        {
            ContentDb db = LoadDb();

            RunReport closest;
            RunReport loss = FindFirstSeed(
                db,
                GlassArchive,
                Policy.Reckless,
                r => !r.Capped && r.Phase == RunPhase.Defeat && r.DefeatReason == DefeatReason.Lockdown,
                out closest);
            if (loss == null)
            {
                Assert.Fail(string.Format(
                    "No Lockdown defeat in seeds {0}..{1} with Reckless. Best: seed {2}, phase {3}, DefeatReason {4}, completed {5}, player turns {6}.",
                    FirstSeed, LastSeed, closest.Seed, closest.Phase, closest.DefeatReason,
                    closest.CompletedNodeIds.Count, closest.PlayerTurns));
            }

            Assert.IsTrue(HasKind(loss.LastEvents, EventKind.Lockdown), "final event list contains Lockdown");

            TestContext.WriteLine(string.Format(
                "Reckless Lockdown defeat at seed {0} (branch {1}), {2} commands, {3} player turns",
                loss.Seed, GlassArchive, loss.Commands.Count, loss.PlayerTurns));
        }

        private static ContentDb LoadDb()
        {
            return ContentLoader.Load(File.ReadAllText(TestPaths.ContentFile("traceback_content.json")));
        }

        // Scans seeds FirstSeed..LastSeed in order and returns the first run that matches.
        // closest receives the run with the most completed nodes (then most player turns) when none match.
        private static RunReport FindFirstSeed(ContentDb db, string branch, Policy policy, Func<RunReport, bool> matches, out RunReport closest)
        {
            closest = null;
            for (ulong seed = FirstSeed; seed <= LastSeed; seed++)
            {
                RunReport report = PlayRun(db, seed, branch, policy);
                if (matches(report))
                {
                    return report;
                }

                if (closest == null || Progress(report) > Progress(closest))
                {
                    closest = report;
                }
            }

            return null;
        }

        private static long Progress(RunReport report)
        {
            return report.CompletedNodeIds.Count * 100000L + report.PlayerTurns;
        }

        private static RunReport PlayRun(ContentDb db, ulong seed, string branch, Policy policy)
        {
            CommandResult started = RunEngine.StartRun(db, seed);
            Assert.IsTrue(started.Ok, "StartRun failed for seed " + seed);

            RunState state = started.State;
            RunPhase previous = state.Phase;
            var report = new RunReport { Seed = seed, Branch = branch, Policy = policy };

            while (state.Phase != RunPhase.Victory && state.Phase != RunPhase.Defeat)
            {
                if (report.Commands.Count >= MaxCommands)
                {
                    report.Capped = true;
                    break;
                }

                string line;
                GameCommand command = Choose(db, state, branch, policy, out line);
                CommandResult result = RunEngine.Execute(db, state, command);
                Assert.IsTrue(result.Ok, string.Format(
                    "seed {0}, command {1} ({2}) returned {3}", seed, report.Commands.Count + 1, line, result.Error));

                report.Commands.Add(line);
                foreach (GameEvent e in result.Events)
                {
                    if (e.Kind == EventKind.TurnStarted)
                    {
                        report.PlayerTurns++;
                    }
                }

                if (result.State.Phase == RunPhase.Reward && previous != RunPhase.Reward)
                {
                    report.RewardVisits++;
                }

                previous = result.State.Phase;
                state = result.State;
                report.LastEvents = result.Events;
            }

            report.Phase = state.Phase;
            report.DefeatReason = state.DefeatReason;
            report.FinalRngState = state.RngState;
            report.CompletedNodeIds = new List<string>(state.CompletedNodeIds);
            return report;
        }

        private static GameCommand Choose(ContentDb db, RunState state, string branch, Policy policy, out string line)
        {
            if (state.Phase == RunPhase.Map)
            {
                string node = ChooseNode(db, state, branch);
                line = "SelectNode " + node;
                return new SelectNode(state.Revision, node);
            }

            if (state.Phase == RunPhase.Combat)
            {
                int instanceId = policy == Policy.Careful ? PickCareful(db, state) : PickReckless(db, state);
                if (instanceId < 0)
                {
                    line = "EndTurn";
                    return new EndTurn(state.Revision);
                }

                line = "PlayCard " + instanceId + " " + CombatRules.TemplateOf(state, instanceId);
                return new PlayCard(state.Revision, instanceId);
            }

            if (state.Phase == RunPhase.Reward)
            {
                if (policy == Policy.Careful)
                {
                    return ChooseCarefulReward(db, state, out line);
                }

                // Reckless does not care about rewards: it always takes the first offer.
                line = "ChooseReward 0";
                return new ChooseReward(state.Revision, 0);
            }

            throw new InvalidOperationException("No scripted command for phase " + state.Phase);
        }

        // Map: the first node is relay_gate; afterwards the requested branch if it is available,
        // otherwise the first available node (mainframe is the only option after a branch).
        private static string ChooseNode(ContentDb db, RunState state, string branch)
        {
            if (state.CompletedNodeIds.Count == 0)
            {
                return db.StartNodeId;
            }

            IReadOnlyList<string> available = RunEngine.AvailableNodes(db, state);
            foreach (string node in available)
            {
                if (node == branch)
                {
                    return node;
                }
            }

            if (available.Count == 0)
            {
                throw new InvalidOperationException("No node available after " + string.Join(",", state.CompletedNodeIds));
            }

            return available[0];
        }

        // Careful combat policy. Returns the instance id to play, or -1 to end the turn.
        // Candidates: playable cards whose TraceAfter + intent trace (Trace intents only) + CarefulTraceMargin
        // stays below TraceMax. Qualifying cards are those that deal damage, or gain shield while the current
        // Attack intent is larger than the player's shield. Priority: lethal damage, then needed shield, then damage.
        // Cards with no damage and no needed shield (for example Overclock, Cold Cache) are never played.
        private static int PickCareful(ContentDb db, RunState state)
        {
            CombatState combat = state.Combat;
            IntentDef intent = CombatRules.CurrentIntent(db, state);
            int traceReserve = intent.Kind == IntentKind.Trace ? intent.Amount : 0;
            bool shieldNeeded = intent.Kind == IntentKind.Attack && intent.Amount > combat.PlayerShield;

            int best = -1;
            int bestScore = 0;
            foreach (int instanceId in combat.Hand)
            {
                CardPreview preview = RunEngine.Preview(db, state, instanceId);
                if (!preview.Playable)
                {
                    continue;
                }

                if (preview.TraceAfter + traceReserve + CarefulTraceMargin >= db.Rules.TraceMax)
                {
                    continue;
                }

                CardDef card = db.Cards[CombatRules.TemplateOf(state, instanceId)];
                int damage = 0;
                int shield = 0;
                int enemyShieldLeft = combat.EnemyShield;
                foreach (EffectDef effect in card.Effects)
                {
                    if (effect.Kind == EffectKind.Damage)
                    {
                        int absorbed = Math.Min(enemyShieldLeft, effect.Amount);
                        enemyShieldLeft -= absorbed;
                        damage += effect.Amount - absorbed;
                    }
                    else if (effect.Kind == EffectKind.DirectDamage)
                    {
                        damage += effect.Amount;
                    }
                    else if (effect.Kind == EffectKind.Shield)
                    {
                        shield += effect.Amount;
                    }
                }

                int score;
                if (damage > 0 && damage >= combat.EnemyIntegrity)
                {
                    score = LethalScore + damage;
                }
                else if (shield > 0 && shieldNeeded)
                {
                    score = ShieldScore + shield;
                }
                else if (damage > 0)
                {
                    score = DamageScore + damage;
                }
                else
                {
                    continue;
                }

                if (score > bestScore)
                {
                    best = instanceId;
                    bestScore = score;
                }
            }

            return best;
        }

        // Reckless combat policy: play the playable card with the highest TraceDelta, ignoring WouldLockdown.
        // Returns -1 (end turn) when nothing is playable. Ties go to the first card in hand order.
        private static int PickReckless(ContentDb db, RunState state)
        {
            int best = -1;
            int bestDelta = int.MinValue;
            foreach (int instanceId in state.Combat.Hand)
            {
                CardPreview preview = RunEngine.Preview(db, state, instanceId);
                if (!preview.Playable)
                {
                    continue;
                }

                int delta = db.Cards[CombatRules.TemplateOf(state, instanceId)].TraceDelta;
                if (best < 0 || delta > bestDelta)
                {
                    best = instanceId;
                    bestDelta = delta;
                }
            }

            return best;
        }

        // Careful reward rule: take the first offer (index 0) that the Careful policy plays, i.e. a card with a
        // damage or shield effect. Overclock (bandwidth only) is never played by Careful, so when index 0 is
        // Overclock the next playable offer is taken instead. If no offer is playable, skip.
        private static GameCommand ChooseCarefulReward(ContentDb db, RunState state, out string line)
        {
            for (int i = 0; i < state.PendingRewards.Count; i++)
            {
                if (PlaysWellForCareful(db.Cards[state.PendingRewards[i]]))
                {
                    line = "ChooseReward " + i;
                    return new ChooseReward(state.Revision, i);
                }
            }

            line = "SkipReward";
            return new SkipReward(state.Revision);
        }

        private static bool PlaysWellForCareful(CardDef card)
        {
            foreach (EffectDef effect in card.Effects)
            {
                if (effect.Kind == EffectKind.Damage || effect.Kind == EffectKind.DirectDamage || effect.Kind == EffectKind.Shield)
                {
                    return true;
                }
            }

            return false;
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
    }
}
