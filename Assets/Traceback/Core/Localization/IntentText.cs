using System;

namespace Traceback.Core
{
    public static class IntentText
    {
        public static string Describe(IntentDef intent, TextCatalog catalog, string lang)
        {
            if (intent == null)
            {
                throw new ArgumentNullException("intent");
            }

            if (catalog == null)
            {
                throw new ArgumentNullException("catalog");
            }

            switch (intent.Kind)
            {
                case IntentKind.Attack:
                    return catalog.Get(lang, "intent.attack", intent.Amount);
                case IntentKind.Shield:
                    return catalog.Get(lang, "intent.shield", intent.Amount);
                case IntentKind.Trace:
                    return catalog.Get(lang, "intent.trace", intent.Amount);
                default:
                    throw new ArgumentOutOfRangeException("intent", "Unknown intent kind: " + intent.Kind);
            }
        }
    }
}
