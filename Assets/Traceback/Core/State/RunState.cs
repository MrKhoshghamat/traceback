using System;
using System.Collections.Generic;

namespace Traceback.Core
{
    public sealed class RunState
    {
        private List<CardInstance> _deck = new List<CardInstance>();
        private List<string> _completedNodeIds = new List<string>();
        private List<string> _pendingRewards = new List<string>();

        public int SchemaVersion { get; set; }

        public int Revision { get; set; }

        public ulong Seed { get; set; }

        public ulong RngState { get; set; }

        public RunPhase Phase { get; set; }

        public DefeatReason DefeatReason { get; set; }

        public int PlayerIntegrity { get; set; }

        public int PlayerMaxIntegrity { get; set; }

        public List<CardInstance> Deck
        {
            get { return _deck; }
            set { _deck = value ?? throw new ArgumentNullException("value"); }
        }

        public int NextInstanceId { get; set; }

        public string CurrentNodeId { get; set; }

        public List<string> CompletedNodeIds
        {
            get { return _completedNodeIds; }
            set { _completedNodeIds = value ?? throw new ArgumentNullException("value"); }
        }

        public string ChosenBranchId { get; set; }

        public CombatState Combat { get; set; }

        public List<string> PendingRewards
        {
            get { return _pendingRewards; }
            set { _pendingRewards = value ?? throw new ArgumentNullException("value"); }
        }

        public bool TutorialSeen { get; set; }

        public RunState Clone()
        {
            return new RunState
            {
                SchemaVersion = SchemaVersion,
                Revision = Revision,
                Seed = Seed,
                RngState = RngState,
                Phase = Phase,
                DefeatReason = DefeatReason,
                PlayerIntegrity = PlayerIntegrity,
                PlayerMaxIntegrity = PlayerMaxIntegrity,
                Deck = new List<CardInstance>(_deck),
                NextInstanceId = NextInstanceId,
                CurrentNodeId = CurrentNodeId,
                CompletedNodeIds = new List<string>(_completedNodeIds),
                ChosenBranchId = ChosenBranchId,
                Combat = Combat == null ? null : Combat.Clone(),
                PendingRewards = new List<string>(_pendingRewards),
                TutorialSeen = TutorialSeen
            };
        }
    }
}
