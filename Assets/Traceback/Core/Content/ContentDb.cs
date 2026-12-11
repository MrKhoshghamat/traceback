using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Traceback.Core
{
    // Immutable after construction. Ids in the *Order lists keep the order of the source file.
    // Duplicate ids passed to the constructor throw ArgumentException.
    public sealed class ContentDb
    {
        public ContentDb(
            int schemaVersion,
            RulesDef rules,
            IEnumerable<CardDef> cards,
            IEnumerable<EnemyDef> enemies,
            IEnumerable<NodeDef> nodes,
            string startNodeId,
            IEnumerable<string> starterDeck,
            IEnumerable<string> rewardPool)
        {
            if (rules == null)
            {
                throw new ArgumentNullException("rules");
            }

            if (cards == null || enemies == null || nodes == null || starterDeck == null || rewardPool == null)
            {
                throw new ArgumentNullException("cards, enemies, nodes, starterDeck or rewardPool");
            }

            SchemaVersion = schemaVersion;
            Rules = rules;
            StartNodeId = startNodeId;

            var cardOrder = new List<string>();
            var cardMap = new Dictionary<string, CardDef>(StringComparer.Ordinal);
            foreach (CardDef card in cards)
            {
                cardMap.Add(card.Id, card);
                cardOrder.Add(card.Id);
            }

            var enemyOrder = new List<string>();
            var enemyMap = new Dictionary<string, EnemyDef>(StringComparer.Ordinal);
            foreach (EnemyDef enemy in enemies)
            {
                enemyMap.Add(enemy.Id, enemy);
                enemyOrder.Add(enemy.Id);
            }

            var nodeOrder = new List<string>();
            var nodeMap = new Dictionary<string, NodeDef>(StringComparer.Ordinal);
            foreach (NodeDef node in nodes)
            {
                nodeMap.Add(node.Id, node);
                nodeOrder.Add(node.Id);
            }

            Cards = new ReadOnlyDictionary<string, CardDef>(cardMap);
            Enemies = new ReadOnlyDictionary<string, EnemyDef>(enemyMap);
            Nodes = new ReadOnlyDictionary<string, NodeDef>(nodeMap);
            CardOrder = cardOrder.AsReadOnly();
            EnemyOrder = enemyOrder.AsReadOnly();
            NodeOrder = nodeOrder.AsReadOnly();
            StarterDeck = new List<string>(starterDeck).AsReadOnly();
            RewardPool = new List<string>(rewardPool).AsReadOnly();
        }

        public int SchemaVersion { get; }

        public RulesDef Rules { get; }

        public IReadOnlyDictionary<string, CardDef> Cards { get; }

        public IReadOnlyDictionary<string, EnemyDef> Enemies { get; }

        public IReadOnlyDictionary<string, NodeDef> Nodes { get; }

        public IReadOnlyList<string> StarterDeck { get; }

        public IReadOnlyList<string> RewardPool { get; }

        public string StartNodeId { get; }

        public IReadOnlyList<string> CardOrder { get; }

        public IReadOnlyList<string> NodeOrder { get; }

        public IReadOnlyList<string> EnemyOrder { get; }
    }
}
