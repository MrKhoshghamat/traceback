using System;
using System.Collections.Generic;
using System.Globalization;

namespace Traceback.Core
{
    // Builds card descriptions from content data plus catalog keys.
    public static class CardText
    {
        public static string Describe(CardDef card, TextCatalog catalog, string lang)
        {
            return Describe(card, null, catalog, lang);
        }

        public static string Describe(CardDef card, RulesDef rules, TextCatalog catalog, string lang)
        {
            if (card == null)
            {
                throw new ArgumentNullException("card");
            }

            if (catalog == null)
            {
                throw new ArgumentNullException("catalog");
            }

            var lines = new List<string>();
            foreach (EffectDef effect in card.Effects)
            {
                lines.Add(DescribeEffect(effect, rules, catalog, lang));
            }

            if (card.TraceDelta != 0)
            {
                string signed = card.TraceDelta > 0
                    ? "+" + card.TraceDelta.ToString(CultureInfo.InvariantCulture)
                    : "-" + Math.Abs((long)card.TraceDelta).ToString(CultureInfo.InvariantCulture);
                lines.Add(catalog.Get(lang, "effect.trace", signed));
            }

            return string.Join("\n", lines);
        }

        private static string DescribeEffect(EffectDef effect, RulesDef rules, TextCatalog catalog, string lang)
        {
            switch (effect.Kind)
            {
                case EffectKind.Damage:
                    return catalog.Get(lang, "effect.damage", effect.Amount);
                case EffectKind.DirectDamage:
                    return catalog.Get(lang, "effect.direct_damage", effect.Amount);
                case EffectKind.Shield:
                    return catalog.Get(lang, "effect.shield", effect.Amount);
                case EffectKind.Draw:
                    return catalog.Get(lang, effect.Amount == 1 ? "effect.draw.one" : "effect.draw.other", effect.Amount);
                case EffectKind.Bandwidth:
                    return rules != null
                        ? catalog.Get(lang, "effect.bandwidth_capped", effect.Amount, rules.BandwidthCap)
                        : catalog.Get(lang, "effect.bandwidth", effect.Amount);
                default:
                    throw new ArgumentOutOfRangeException("effect", "Unknown effect kind: " + effect.Kind);
            }
        }
    }
}
