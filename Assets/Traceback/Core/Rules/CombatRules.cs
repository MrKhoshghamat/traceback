using System;
using System.Collections.Generic;

namespace Traceback.Core
{
    public static class CombatRules
    {
        public static void StartCombat(ContentDb db, RunState run, DeterministicRng rng, string nodeId, List<GameEvent> events)
        {
            NodeDef node = db.Nodes[nodeId];
            EnemyDef enemy = db.Enemies[node.EnemyId];

            var combat = new CombatState
            {
                NodeId = nodeId,
                EnemyId = enemy.Id,
                EnemyIntegrity = enemy.MaxIntegrity,
                EnemyMaxIntegrity = enemy.MaxIntegrity,
                EnemyShield = 0,
                IntentIndex = 0,
                PlayerShield = 0,
                Bandwidth = 0,
                Trace = 0,
                Turn = 0
            };

            foreach (CardInstance card in run.Deck)
            {
                combat.DrawPile.Add(card.InstanceId);
            }

            rng.Shuffle(combat.DrawPile);
            run.Combat = combat;

            events.Add(new GameEvent(EventKind.CombatStarted, enemy.Id, 0, enemy.MaxIntegrity));
            IntentDef intent = enemy.Intents[combat.IntentIndex];
            events.Add(new GameEvent(EventKind.IntentRevealed, KindName(intent.Kind), intent.Amount, combat.IntentIndex));

            StartPlayerTurn(db, run, rng, events);
        }

        public static void Draw(ContentDb db, RunState run, DeterministicRng rng, int count, List<GameEvent> events)
        {
            CombatState combat = run.Combat;
            int drawn = 0;

            for (int i = 0; i < count; i++)
            {
                if (combat.Hand.Count >= db.Rules.HandCap)
                {
                    break;
                }

                if (combat.DrawPile.Count == 0)
                {
                    if (combat.DiscardPile.Count == 0)
                    {
                        break;
                    }

                    int moved = combat.DiscardPile.Count;
                    combat.DrawPile.AddRange(combat.DiscardPile);
                    combat.DiscardPile.Clear();
                    rng.Shuffle(combat.DrawPile);
                    events.Add(new GameEvent(EventKind.Reshuffled, "player", moved, combat.DrawPile.Count));
                }

                int last = combat.DrawPile.Count - 1;
                int instanceId = combat.DrawPile[last];
                combat.DrawPile.RemoveAt(last);
                combat.Hand.Add(instanceId);
                drawn++;
            }

            if (drawn > 0)
            {
                events.Add(new GameEvent(EventKind.CardsDrawn, "player", drawn, combat.Hand.Count));
            }
        }

        public static CombatOutcome PlayCard(ContentDb db, RunState run, DeterministicRng rng, int instanceId, List<GameEvent> events)
        {
            CombatState combat = run.Combat;
            CardDef card = db.Cards[TemplateOf(run, instanceId)];

            combat.Bandwidth -= card.Cost;
            combat.Hand.Remove(instanceId);
            events.Add(new GameEvent(EventKind.CardPlayed, card.Id, card.Cost, instanceId));

            foreach (EffectDef effect in card.Effects)
            {
                switch (effect.Kind)
                {
                    case EffectKind.Damage:
                        DealNormalDamage(run, true, effect.Amount, events);
                        break;

                    case EffectKind.DirectDamage:
                        DealDirectDamage(run, true, effect.Amount, events);
                        break;

                    case EffectKind.Shield:
                        combat.PlayerShield += effect.Amount;
                        events.Add(new GameEvent(EventKind.ShieldGained, "player", effect.Amount, combat.PlayerShield));
                        break;

                    case EffectKind.Draw:
                        Draw(db, run, rng, effect.Amount, events);
                        break;

                    case EffectKind.Bandwidth:
                    {
                        int before = combat.Bandwidth;
                        int gained = Math.Min(db.Rules.BandwidthCap, before + effect.Amount) - before;
                        combat.Bandwidth = before + gained;
                        events.Add(new GameEvent(EventKind.BandwidthGained, "player", gained, combat.Bandwidth));
                        break;
                    }

                    default:
                        throw new InvalidOperationException("Unknown effect kind: " + effect.Kind);
                }
            }

            if (card.TraceDelta != 0)
            {
                int old = combat.Trace;
                combat.Trace = Clamp(old + card.TraceDelta, 0, db.Rules.TraceMax);
                events.Add(new GameEvent(EventKind.TraceChanged, "card", combat.Trace - old, combat.Trace));
            }

            combat.DiscardPile.Add(instanceId);

            if (combat.Trace >= db.Rules.TraceMax)
            {
                events.Add(new GameEvent(EventKind.Lockdown, "player", 0, combat.Trace));
                return CombatOutcome.Lockdown;
            }

            if (combat.EnemyIntegrity == 0)
            {
                events.Add(new GameEvent(EventKind.EnemyDefeated, combat.EnemyId, 0, 0));
                return CombatOutcome.EnemyDefeated;
            }

            return CombatOutcome.Continue;
        }

        public static CombatOutcome EndTurn(ContentDb db, RunState run, DeterministicRng rng, List<GameEvent> events)
        {
            CombatState combat = run.Combat;

            if (combat.Hand.Count > 0)
            {
                int discarded = combat.Hand.Count;
                combat.DiscardPile.AddRange(combat.Hand);
                combat.Hand.Clear();
                events.Add(new GameEvent(EventKind.HandDiscarded, "player", discarded, combat.DiscardPile.Count));
            }

            if (combat.EnemyShield > 0)
            {
                events.Add(new GameEvent(EventKind.ShieldCleared, "enemy", combat.EnemyShield, 0));
                combat.EnemyShield = 0;
            }

            EnemyDef enemy = db.Enemies[combat.EnemyId];
            IntentDef intent = enemy.Intents[combat.IntentIndex];
            events.Add(new GameEvent(EventKind.IntentExecuted, KindName(intent.Kind), intent.Amount, combat.IntentIndex));

            switch (intent.Kind)
            {
                case IntentKind.Attack:
                    DealNormalDamage(run, false, intent.Amount, events);
                    if (run.PlayerIntegrity == 0)
                    {
                        events.Add(new GameEvent(EventKind.PlayerDefeated, "player", 0, 0));
                        return CombatOutcome.PlayerDefeated;
                    }

                    break;

                case IntentKind.Shield:
                    combat.EnemyShield += intent.Amount;
                    events.Add(new GameEvent(EventKind.ShieldGained, "enemy", intent.Amount, combat.EnemyShield));
                    break;

                case IntentKind.Trace:
                {
                    int old = combat.Trace;
                    combat.Trace = Math.Min(db.Rules.TraceMax, combat.Trace + intent.Amount);
                    events.Add(new GameEvent(EventKind.TraceChanged, "intent", combat.Trace - old, combat.Trace));
                    if (combat.Trace >= db.Rules.TraceMax)
                    {
                        events.Add(new GameEvent(EventKind.Lockdown, "player", 0, combat.Trace));
                        return CombatOutcome.Lockdown;
                    }

                    break;
                }

                default:
                    throw new InvalidOperationException("Unknown intent kind: " + intent.Kind);
            }

            {
                int old = combat.Trace;
                combat.Trace = Math.Min(db.Rules.TraceMax, combat.Trace + db.Rules.BaseEndTurnTrace);
                events.Add(new GameEvent(EventKind.TraceChanged, "base", combat.Trace - old, combat.Trace));
                if (combat.Trace >= db.Rules.TraceMax)
                {
                    events.Add(new GameEvent(EventKind.Lockdown, "player", 0, combat.Trace));
                    return CombatOutcome.Lockdown;
                }
            }

            combat.IntentIndex = (combat.IntentIndex + 1) % enemy.Intents.Count;
            IntentDef next = enemy.Intents[combat.IntentIndex];
            events.Add(new GameEvent(EventKind.IntentRevealed, KindName(next.Kind), next.Amount, combat.IntentIndex));

            StartPlayerTurn(db, run, rng, events);
            return CombatOutcome.Continue;
        }

        public static IntentDef CurrentIntent(ContentDb db, RunState run)
        {
            if (run.Combat == null)
            {
                return null;
            }

            EnemyDef enemy = db.Enemies[run.Combat.EnemyId];
            return enemy.Intents[run.Combat.IntentIndex];
        }

        public static CardPreview Preview(ContentDb db, RunState run, int instanceId)
        {
            if (run.Combat == null)
            {
                return new CardPreview(false, ErrorCode.NoActiveCombat, 0, 0, 0, false);
            }

            CombatState combat = run.Combat;
            bool atMax = combat.Trace >= db.Rules.TraceMax;

            if (!combat.Hand.Contains(instanceId))
            {
                return new CardPreview(false, ErrorCode.CardNotInHand, 0, combat.Trace, combat.Trace, atMax);
            }

            CardDef card = db.Cards[TemplateOf(run, instanceId)];
            int traceAfter = Clamp(combat.Trace + card.TraceDelta, 0, db.Rules.TraceMax);
            bool wouldLockdown = traceAfter >= db.Rules.TraceMax;
            ErrorCode error = card.Cost > combat.Bandwidth ? ErrorCode.InsufficientBandwidth : ErrorCode.None;

            return new CardPreview(error == ErrorCode.None, error, card.Cost, combat.Trace, traceAfter, wouldLockdown);
        }

        public static string TemplateOf(RunState run, int instanceId)
        {
            foreach (CardInstance card in run.Deck)
            {
                if (card.InstanceId == instanceId)
                {
                    return card.TemplateId;
                }
            }

            return null;
        }

        private static void StartPlayerTurn(ContentDb db, RunState run, DeterministicRng rng, List<GameEvent> events)
        {
            CombatState combat = run.Combat;
            combat.Turn += 1;

            if (combat.PlayerShield > 0)
            {
                events.Add(new GameEvent(EventKind.ShieldCleared, "player", combat.PlayerShield, 0));
                combat.PlayerShield = 0;
            }

            combat.Bandwidth = db.Rules.TurnBandwidth;
            events.Add(new GameEvent(EventKind.TurnStarted, "player", 0, combat.Turn));
            Draw(db, run, rng, db.Rules.DrawPerTurn, events);
        }

        // Damage to the enemy (toEnemy) or to the player. Shield lives in CombatState, integrity in the enemy's
        // CombatState.EnemyIntegrity or RunState.PlayerIntegrity.
        private static void DealNormalDamage(RunState run, bool toEnemy, int amount, List<GameEvent> events)
        {
            CombatState combat = run.Combat;
            string side = toEnemy ? "enemy" : "player";
            int shield = toEnemy ? combat.EnemyShield : combat.PlayerShield;
            int integrity = toEnemy ? combat.EnemyIntegrity : run.PlayerIntegrity;

            int absorbed = Math.Min(shield, amount);
            shield -= absorbed;
            integrity = Math.Max(0, integrity - (amount - absorbed));

            if (toEnemy)
            {
                combat.EnemyShield = shield;
                combat.EnemyIntegrity = integrity;
            }
            else
            {
                combat.PlayerShield = shield;
                run.PlayerIntegrity = integrity;
            }

            if (absorbed > 0)
            {
                events.Add(new GameEvent(EventKind.ShieldAbsorbed, side, absorbed, shield));
            }

            events.Add(new GameEvent(EventKind.DamageDealt, side, amount - absorbed, integrity));
        }

        private static void DealDirectDamage(RunState run, bool toEnemy, int amount, List<GameEvent> events)
        {
            CombatState combat = run.Combat;
            string side = toEnemy ? "enemy" : "player";
            int integrity = toEnemy ? combat.EnemyIntegrity : run.PlayerIntegrity;

            integrity = Math.Max(0, integrity - amount);

            if (toEnemy)
            {
                combat.EnemyIntegrity = integrity;
            }
            else
            {
                run.PlayerIntegrity = integrity;
            }

            events.Add(new GameEvent(EventKind.DamageDealt, side, amount, integrity));
        }

        private static int Clamp(int value, int min, int max)
        {
            return Math.Max(min, Math.Min(max, value));
        }

        private static string KindName(IntentKind kind)
        {
            return kind.ToString().ToLowerInvariant();
        }
    }
}
