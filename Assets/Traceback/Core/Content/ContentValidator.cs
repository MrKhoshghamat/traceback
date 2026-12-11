using System;
using System.Collections.Generic;

namespace Traceback.Core
{
    public static class ContentValidator
    {
        public static IReadOnlyList<string> Validate(ContentDb db)
        {
            if (db == null)
            {
                throw new ArgumentNullException("db");
            }

            var problems = new List<string>();
            ValidateRules(db.Rules, problems);
            ValidateCards(db, problems);
            ValidateEnemies(db, problems);
            ValidateNodes(db, problems);
            ValidateStarterDeckAndRewards(db, problems);
            return problems.AsReadOnly();
        }

        private static void ValidateRules(RulesDef r, List<string> problems)
        {
            RequirePositive("rules.startIntegrity", r.StartIntegrity, problems);
            RequirePositive("rules.traceMax", r.TraceMax, problems);
            RequirePositive("rules.baseEndTurnTrace", r.BaseEndTurnTrace, problems);
            RequirePositive("rules.turnBandwidth", r.TurnBandwidth, problems);
            RequirePositive("rules.bandwidthCap", r.BandwidthCap, problems);
            RequirePositive("rules.drawPerTurn", r.DrawPerTurn, problems);
            RequirePositive("rules.handCap", r.HandCap, problems);
            RequirePositive("rules.rewardHeal", r.RewardHeal, problems);
            RequirePositive("rules.rewardChoiceCount", r.RewardChoiceCount, problems);

            if (r.BandwidthCap < r.TurnBandwidth)
            {
                problems.Add("rules.bandwidthCap (" + r.BandwidthCap + ") must be >= rules.turnBandwidth (" + r.TurnBandwidth + ")");
            }

            if (r.HandCap < r.DrawPerTurn)
            {
                problems.Add("rules.handCap (" + r.HandCap + ") must be >= rules.drawPerTurn (" + r.DrawPerTurn + ")");
            }
        }

        private static void RequirePositive(string field, int value, List<string> problems)
        {
            if (value <= 0)
            {
                problems.Add(field + " must be > 0 (found " + value + ")");
            }
        }

        private static void ValidateCards(ContentDb db, List<string> problems)
        {
            foreach (string id in db.CardOrder)
            {
                CardDef card = db.Cards[id];
                if (card.Cost < 0)
                {
                    problems.Add("card '" + id + "': cost must be >= 0 (found " + card.Cost + ")");
                }

                if (card.Effects.Count == 0)
                {
                    problems.Add("card '" + id + "': needs at least one effect");
                }

                foreach (EffectDef effect in card.Effects)
                {
                    if (effect.Amount <= 0)
                    {
                        problems.Add("card '" + id + "': effect " + effect.Kind + " amount must be > 0 (found " + effect.Amount + ")");
                    }
                }
            }
        }

        private static void ValidateEnemies(ContentDb db, List<string> problems)
        {
            foreach (string id in db.EnemyOrder)
            {
                EnemyDef enemy = db.Enemies[id];
                if (enemy.MaxIntegrity <= 0)
                {
                    problems.Add("enemy '" + id + "': maxIntegrity must be > 0 (found " + enemy.MaxIntegrity + ")");
                }

                bool hasPositiveIntent = false;
                foreach (IntentDef intent in enemy.Intents)
                {
                    if (intent.Amount > 0)
                    {
                        hasPositiveIntent = true;
                        break;
                    }
                }

                if (!hasPositiveIntent)
                {
                    problems.Add("enemy '" + id + "': needs at least one intent with amount > 0");
                }
            }
        }

        private static void ValidateNodes(ContentDb db, List<string> problems)
        {
            foreach (string id in db.NodeOrder)
            {
                NodeDef node = db.Nodes[id];
                if (!db.Enemies.ContainsKey(node.EnemyId))
                {
                    problems.Add("node '" + id + "': enemy '" + node.EnemyId + "' does not exist");
                }

                foreach (string next in node.Next)
                {
                    if (!db.Nodes.ContainsKey(next))
                    {
                        problems.Add("node '" + id + "': next node '" + next + "' does not exist");
                    }
                }
            }

            bool startExists = db.Nodes.ContainsKey(db.StartNodeId);
            if (!startExists)
            {
                problems.Add("startNode '" + db.StartNodeId + "' does not exist");
            }
            else if (db.Nodes[db.StartNodeId].Kind != NodeKind.Start)
            {
                problems.Add("startNode '" + db.StartNodeId + "' must be of kind start");
            }

            var bosses = new List<string>();
            foreach (string id in db.NodeOrder)
            {
                if (db.Nodes[id].Kind == NodeKind.Boss)
                {
                    bosses.Add(id);
                }
            }

            if (bosses.Count != 1)
            {
                problems.Add("exactly one boss node is required (found " + bosses.Count + ")");
            }

            if (!startExists)
            {
                return;
            }

            var reachable = new HashSet<string>(StringComparer.Ordinal);
            var queue = new Queue<string>();
            reachable.Add(db.StartNodeId);
            queue.Enqueue(db.StartNodeId);
            while (queue.Count > 0)
            {
                NodeDef current = db.Nodes[queue.Dequeue()];
                foreach (string next in current.Next)
                {
                    if (db.Nodes.ContainsKey(next) && reachable.Add(next))
                    {
                        queue.Enqueue(next);
                    }
                }
            }

            foreach (string boss in bosses)
            {
                if (!reachable.Contains(boss))
                {
                    problems.Add("boss node '" + boss + "' is not reachable from startNode '" + db.StartNodeId + "'");
                }
            }
        }

        private static void ValidateStarterDeckAndRewards(ContentDb db, List<string> problems)
        {
            if (db.StarterDeck.Count == 0)
            {
                problems.Add("starterDeck must not be empty");
            }

            foreach (string id in db.StarterDeck)
            {
                if (!db.Cards.ContainsKey(id))
                {
                    problems.Add("starterDeck contains unknown card '" + id + "'");
                }
            }

            var distinct = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in db.RewardPool)
            {
                if (!db.Cards.ContainsKey(id))
                {
                    problems.Add("rewardPool contains unknown card '" + id + "'");
                }

                if (!distinct.Add(id))
                {
                    problems.Add("rewardPool contains duplicate card '" + id + "'");
                }
            }

            if (db.RewardPool.Count < db.Rules.RewardChoiceCount)
            {
                problems.Add("rewardPool has " + db.RewardPool.Count + " cards but rules.rewardChoiceCount is "
                    + db.Rules.RewardChoiceCount);
            }
        }
    }
}
