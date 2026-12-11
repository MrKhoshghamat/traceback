using System;
using System.Collections.Generic;
using Traceback.Core;

namespace Traceback.Presentation
{
    // Turns game events into log lines for one language. Pure: no state is changed.
    public static class CombatLog
    {
        public static List<string> Lines(Localizer loc, ContentDb db, TextCatalog catalog, RunState state, IReadOnlyList<GameEvent> events)
        {
            var lines = new List<string>();
            if (loc == null || db == null || events == null)
            {
                return lines;
            }

            string enemyId = state != null && state.Combat != null ? state.Combat.EnemyId : null;

            for (int i = 0; i < events.Count; i++)
            {
                GameEvent e = events[i];
                switch (e.Kind)
                {
                    case EventKind.CombatStarted:
                        lines.Clear();
                        enemyId = e.Subject;
                        break;
                    case EventKind.CardPlayed:
                        lines.Add(loc.Text("log.card_played", CardName(loc, db, e.Subject)));
                        break;
                    case EventKind.DamageDealt:
                        lines.Add(loc.Text("log.damage", SideName(loc, db, e.Subject, enemyId), e.Amount));
                        break;
                    case EventKind.ShieldAbsorbed:
                        lines.Add(loc.Text("log.shield_absorbed", e.Amount));
                        break;
                    case EventKind.ShieldGained:
                        lines.Add(loc.Text("log.shield_gained", SideName(loc, db, e.Subject, enemyId), e.Amount));
                        break;
                    case EventKind.CardsDrawn:
                        lines.Add(loc.Text("log.drawn", e.Amount));
                        break;
                    case EventKind.Reshuffled:
                        lines.Add(loc.Text("log.reshuffled"));
                        break;
                    case EventKind.TraceChanged:
                        if (e.Subject == "base")
                        {
                            lines.Add(loc.Text("log.base_trace", e.Amount));
                        }
                        else
                        {
                            lines.Add(loc.Text("log.trace", e.Value - e.Amount, e.Value));
                        }

                        break;
                    case EventKind.IntentExecuted:
                        IntentKind kind;
                        if (catalog != null && Enum.TryParse(e.Subject, true, out kind))
                        {
                            string intent = IntentText.Describe(new IntentDef(kind, e.Amount), catalog, loc.Lang);
                            lines.Add(loc.Text("log.intent", EnemyName(loc, db, enemyId), intent));
                        }

                        break;
                    case EventKind.EnemyDefeated:
                        lines.Add(loc.Text("log.enemy_defeated", EnemyName(loc, db, string.IsNullOrEmpty(e.Subject) ? enemyId : e.Subject)));
                        break;
                    case EventKind.Lockdown:
                        lines.Add(loc.Text("log.lockdown"));
                        break;
                    case EventKind.PlayerDefeated:
                        lines.Add(loc.Text("log.player_defeated"));
                        break;
                    case EventKind.BandwidthGained:
                        lines.Add(loc.Text("log.bandwidth", e.Amount));
                        break;
                    case EventKind.TurnStarted:
                        lines.Add(loc.Text("log.turn", e.Value));
                        break;
                }
            }

            return lines;
        }

        private static string CardName(Localizer loc, ContentDb db, string cardId)
        {
            CardDef card;
            if (cardId != null && db.Cards.TryGetValue(cardId, out card))
            {
                return loc.Text(card.NameKey);
            }

            return cardId ?? string.Empty;
        }

        private static string EnemyName(Localizer loc, ContentDb db, string enemyId)
        {
            EnemyDef enemy;
            if (enemyId != null && db.Enemies.TryGetValue(enemyId, out enemy))
            {
                return loc.Text(enemy.NameKey);
            }

            return enemyId ?? string.Empty;
        }

        private static string SideName(Localizer loc, ContentDb db, string subject, string enemyId)
        {
            if (subject == "player")
            {
                return loc.Text("subject.player");
            }

            return EnemyName(loc, db, enemyId);
        }
    }
}
