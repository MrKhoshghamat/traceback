using System;
using System.Collections.Generic;

namespace Traceback.Core
{
    public sealed class CombatState
    {
        private List<int> _drawPile = new List<int>();
        private List<int> _hand = new List<int>();
        private List<int> _discardPile = new List<int>();

        public string NodeId { get; set; }

        public string EnemyId { get; set; }

        public int EnemyIntegrity { get; set; }

        public int EnemyMaxIntegrity { get; set; }

        public int EnemyShield { get; set; }

        public int IntentIndex { get; set; }

        public int PlayerShield { get; set; }

        public int Bandwidth { get; set; }

        public int Trace { get; set; }

        public int Turn { get; set; }

        // Top of the pile is the LAST element.
        public List<int> DrawPile
        {
            get { return _drawPile; }
            set { _drawPile = value ?? throw new ArgumentNullException("value"); }
        }

        // Left to right.
        public List<int> Hand
        {
            get { return _hand; }
            set { _hand = value ?? throw new ArgumentNullException("value"); }
        }

        // Oldest first.
        public List<int> DiscardPile
        {
            get { return _discardPile; }
            set { _discardPile = value ?? throw new ArgumentNullException("value"); }
        }

        public CombatState Clone()
        {
            return new CombatState
            {
                NodeId = NodeId,
                EnemyId = EnemyId,
                EnemyIntegrity = EnemyIntegrity,
                EnemyMaxIntegrity = EnemyMaxIntegrity,
                EnemyShield = EnemyShield,
                IntentIndex = IntentIndex,
                PlayerShield = PlayerShield,
                Bandwidth = Bandwidth,
                Trace = Trace,
                Turn = Turn,
                DrawPile = new List<int>(_drawPile),
                Hand = new List<int>(_hand),
                DiscardPile = new List<int>(_discardPile)
            };
        }
    }
}
