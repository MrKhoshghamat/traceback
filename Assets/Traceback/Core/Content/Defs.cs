using System;
using System.Collections.Generic;

namespace Traceback.Core
{
    public sealed class EffectDef
    {
        public EffectDef(EffectKind kind, int amount)
        {
            Kind = kind;
            Amount = amount;
        }

        public EffectKind Kind { get; }

        public int Amount { get; }
    }

    public sealed class CardDef
    {
        public CardDef(string id, string nameKey, int cost, IReadOnlyList<EffectDef> effects, int traceDelta)
        {
            if (effects == null)
            {
                throw new ArgumentNullException("effects");
            }

            Id = id;
            NameKey = nameKey;
            Cost = cost;
            Effects = new List<EffectDef>(effects).AsReadOnly();
            TraceDelta = traceDelta;
        }

        public string Id { get; }

        public string NameKey { get; }

        public int Cost { get; }

        public IReadOnlyList<EffectDef> Effects { get; }

        public int TraceDelta { get; }
    }

    public sealed class IntentDef
    {
        public IntentDef(IntentKind kind, int amount)
        {
            Kind = kind;
            Amount = amount;
        }

        public IntentKind Kind { get; }

        public int Amount { get; }
    }

    public sealed class EnemyDef
    {
        public EnemyDef(string id, string nameKey, int maxIntegrity, IReadOnlyList<IntentDef> intents)
        {
            if (intents == null)
            {
                throw new ArgumentNullException("intents");
            }

            Id = id;
            NameKey = nameKey;
            MaxIntegrity = maxIntegrity;
            Intents = new List<IntentDef>(intents).AsReadOnly();
        }

        public string Id { get; }

        public string NameKey { get; }

        public int MaxIntegrity { get; }

        public IReadOnlyList<IntentDef> Intents { get; }
    }

    public sealed class NodeDef
    {
        public NodeDef(string id, string nameKey, NodeKind kind, string enemyId, IReadOnlyList<string> next)
        {
            if (next == null)
            {
                throw new ArgumentNullException("next");
            }

            Id = id;
            NameKey = nameKey;
            Kind = kind;
            EnemyId = enemyId;
            Next = new List<string>(next).AsReadOnly();
        }

        public string Id { get; }

        public string NameKey { get; }

        public NodeKind Kind { get; }

        public string EnemyId { get; }

        public IReadOnlyList<string> Next { get; }
    }

    public sealed class RulesDef
    {
        public RulesDef(
            int startIntegrity,
            int traceMax,
            int baseEndTurnTrace,
            int turnBandwidth,
            int bandwidthCap,
            int drawPerTurn,
            int handCap,
            int rewardHeal,
            int rewardChoiceCount)
        {
            StartIntegrity = startIntegrity;
            TraceMax = traceMax;
            BaseEndTurnTrace = baseEndTurnTrace;
            TurnBandwidth = turnBandwidth;
            BandwidthCap = bandwidthCap;
            DrawPerTurn = drawPerTurn;
            HandCap = handCap;
            RewardHeal = rewardHeal;
            RewardChoiceCount = rewardChoiceCount;
        }

        public int StartIntegrity { get; }

        public int TraceMax { get; }

        public int BaseEndTurnTrace { get; }

        public int TurnBandwidth { get; }

        public int BandwidthCap { get; }

        public int DrawPerTurn { get; }

        public int HandCap { get; }

        public int RewardHeal { get; }

        public int RewardChoiceCount { get; }
    }
}
