using System;
using System.Collections.Generic;

namespace Traceback.Core
{
    public static class RunEngine
    {
        public static CommandResult StartRun(ContentDb db, ulong seed)
        {
            var run = new RunState
            {
                SchemaVersion = CoreInfo.SaveSchemaVersion,
                Revision = 1,
                Seed = seed,
                RngState = seed,
                Phase = RunPhase.Map,
                DefeatReason = DefeatReason.None,
                PlayerIntegrity = db.Rules.StartIntegrity,
                PlayerMaxIntegrity = db.Rules.StartIntegrity,
                CurrentNodeId = null,
                ChosenBranchId = null,
                Combat = null,
                TutorialSeen = false
            };

            int id = 1;
            foreach (string template in db.StarterDeck)
            {
                run.Deck.Add(new CardInstance(id, template));
                id++;
            }

            run.NextInstanceId = id;

            var events = new List<GameEvent> { new GameEvent(EventKind.RunStarted, "run", 0, 0) };
            return CommandResult.Success(run, events);
        }

        public static CommandResult Execute(ContentDb db, RunState state, GameCommand command)
        {
            if (command == null)
            {
                throw new ArgumentNullException("command");
            }

            ErrorCode error = Validate(db, state, command);
            if (error != ErrorCode.None)
            {
                return CommandResult.Fail(error, state);
            }

            RunState next = state.Clone();
            var rng = new DeterministicRng(next.RngState);
            var events = new List<GameEvent>();

            Apply(db, next, rng, command, events);

            next.RngState = rng.State;
            next.Revision += 1;
            return CommandResult.Success(next, events);
        }

        public static NodeStatus GetNodeStatus(ContentDb db, RunState state, string nodeId)
        {
            if (state.CompletedNodeIds.Contains(nodeId))
            {
                return NodeStatus.Completed;
            }

            foreach (string available in AvailableNodes(db, state))
            {
                if (available == nodeId)
                {
                    return NodeStatus.Available;
                }
            }

            return NodeStatus.Locked;
        }

        public static IReadOnlyList<string> AvailableNodes(ContentDb db, RunState state)
        {
            var result = new List<string>();

            if (state.CompletedNodeIds.Count == 0)
            {
                result.Add(db.StartNodeId);
                return result;
            }

            string last = state.CompletedNodeIds[state.CompletedNodeIds.Count - 1];
            NodeDef node;
            if (!db.Nodes.TryGetValue(last, out node))
            {
                return result;
            }

            foreach (string next in node.Next)
            {
                NodeDef nextNode;
                bool otherBranch = state.ChosenBranchId != null && next != state.ChosenBranchId
                    && db.Nodes.TryGetValue(next, out nextNode) && nextNode.Kind == NodeKind.Branch;
                if (!state.CompletedNodeIds.Contains(next) && !otherBranch)
                {
                    result.Add(next);
                }
            }

            return result;
        }

        public static CardPreview Preview(ContentDb db, RunState state, int instanceId)
        {
            if (state.Phase != RunPhase.Combat || state.Combat == null)
            {
                return new CardPreview(false, ErrorCode.NoActiveCombat, 0, 0, 0, false);
            }

            return CombatRules.Preview(db, state, instanceId);
        }

        private static ErrorCode Validate(ContentDb db, RunState state, GameCommand command)
        {
            if (state.Phase == RunPhase.Victory || state.Phase == RunPhase.Defeat)
            {
                return ErrorCode.RunFinished;
            }

            if (command.ExpectedRevision != state.Revision)
            {
                return ErrorCode.StaleRevision;
            }

            var select = command as SelectNode;
            if (select != null)
            {
                if (state.Phase != RunPhase.Map)
                {
                    return ErrorCode.WrongPhase;
                }

                if (!db.Nodes.ContainsKey(select.NodeId))
                {
                    return ErrorCode.UnknownNode;
                }

                return GetNodeStatus(db, state, select.NodeId) == NodeStatus.Available
                    ? ErrorCode.None
                    : ErrorCode.NodeUnavailable;
            }

            var play = command as PlayCard;
            if (play != null)
            {
                ErrorCode phase = RequireCombat(state);
                if (phase != ErrorCode.None)
                {
                    return phase;
                }

                if (!state.Combat.Hand.Contains(play.InstanceId))
                {
                    return ErrorCode.CardNotInHand;
                }

                string template = CombatRules.TemplateOf(state, play.InstanceId);
                if (template == null)
                {
                    return ErrorCode.CardNotInHand;
                }

                return db.Cards[template].Cost <= state.Combat.Bandwidth
                    ? ErrorCode.None
                    : ErrorCode.InsufficientBandwidth;
            }

            if (command is EndTurn)
            {
                return RequireCombat(state);
            }

            var choose = command as ChooseReward;
            if (choose != null)
            {
                if (state.Phase != RunPhase.Reward)
                {
                    return ErrorCode.WrongPhase;
                }

                if (choose.Index < 0 || choose.Index >= state.PendingRewards.Count)
                {
                    return ErrorCode.InvalidRewardIndex;
                }

                return ErrorCode.None;
            }

            if (command is SkipReward)
            {
                return state.Phase == RunPhase.Reward ? ErrorCode.None : ErrorCode.WrongPhase;
            }

            if (command is MarkTutorialSeen)
            {
                return state.TutorialSeen ? ErrorCode.WrongPhase : ErrorCode.None;
            }

            throw new ArgumentException("Unknown command type: " + command.GetType().Name, "command");
        }

        private static void Apply(ContentDb db, RunState run, DeterministicRng rng, GameCommand command, List<GameEvent> events)
        {
            var select = command as SelectNode;
            if (select != null)
            {
                NodeDef node = db.Nodes[select.NodeId];
                run.CurrentNodeId = select.NodeId;
                if (node.Kind == NodeKind.Branch)
                {
                    run.ChosenBranchId = select.NodeId;
                }

                run.Phase = RunPhase.Combat;
                events.Add(new GameEvent(EventKind.NodeSelected, select.NodeId, 0, 0));
                CombatRules.StartCombat(db, run, rng, select.NodeId, events);
                return;
            }

            var play = command as PlayCard;
            if (play != null)
            {
                CombatOutcome outcome = CombatRules.PlayCard(db, run, rng, play.InstanceId, events);
                HandleOutcome(db, run, rng, outcome, events);
                return;
            }

            if (command is EndTurn)
            {
                CombatOutcome outcome = CombatRules.EndTurn(db, run, rng, events);
                HandleOutcome(db, run, rng, outcome, events);
                return;
            }

            var choose = command as ChooseReward;
            if (choose != null)
            {
                string template = run.PendingRewards[choose.Index];
                run.Deck.Add(new CardInstance(run.NextInstanceId, template));
                events.Add(new GameEvent(EventKind.RewardChosen, template, 0, run.NextInstanceId));
                run.NextInstanceId += 1;
                Heal(db, run, events);
                run.PendingRewards.Clear();
                run.Phase = RunPhase.Map;
                return;
            }

            if (command is SkipReward)
            {
                events.Add(new GameEvent(EventKind.RewardSkipped, "run", 0, 0));
                Heal(db, run, events);
                run.PendingRewards.Clear();
                run.Phase = RunPhase.Map;
                return;
            }

            if (command is MarkTutorialSeen)
            {
                run.TutorialSeen = true;
                events.Add(new GameEvent(EventKind.TutorialSeen, "run", 0, 0));
            }
        }

        private static void HandleOutcome(ContentDb db, RunState run, DeterministicRng rng, CombatOutcome outcome, List<GameEvent> events)
        {
            switch (outcome)
            {
                case CombatOutcome.Lockdown:
                    run.Phase = RunPhase.Defeat;
                    run.DefeatReason = DefeatReason.Lockdown;
                    return;

                case CombatOutcome.PlayerDefeated:
                    run.Phase = RunPhase.Defeat;
                    run.DefeatReason = DefeatReason.IntegrityDepleted;
                    return;

                case CombatOutcome.EnemyDefeated:
                    string nodeId = run.CurrentNodeId;
                    run.CompletedNodeIds.Add(nodeId);
                    run.Combat = null;

                    if (db.Nodes[nodeId].Kind == NodeKind.Boss)
                    {
                        run.Phase = RunPhase.Victory;
                        events.Add(new GameEvent(EventKind.RunWon, "run", 0, 0));
                        return;
                    }

                    run.Phase = RunPhase.Reward;
                    var pool = new List<string>(db.RewardPool);
                    rng.Shuffle(pool);
                    int count = Math.Min(db.Rules.RewardChoiceCount, pool.Count);
                    for (int i = 0; i < count; i++)
                    {
                        run.PendingRewards.Add(pool[i]);
                        events.Add(new GameEvent(EventKind.RewardOffered, pool[i], i, 0));
                    }

                    return;

                default:
                    return;
            }
        }

        private static void Heal(ContentDb db, RunState run, List<GameEvent> events)
        {
            int old = run.PlayerIntegrity;
            run.PlayerIntegrity = Math.Min(run.PlayerMaxIntegrity, old + db.Rules.RewardHeal);
            events.Add(new GameEvent(EventKind.Healed, "player", run.PlayerIntegrity - old, run.PlayerIntegrity));
        }

        private static ErrorCode RequireCombat(RunState state)
        {
            if (state.Phase != RunPhase.Combat)
            {
                return ErrorCode.WrongPhase;
            }

            return state.Combat == null ? ErrorCode.NoActiveCombat : ErrorCode.None;
        }
    }
}
