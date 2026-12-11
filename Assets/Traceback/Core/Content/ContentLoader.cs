using System;
using System.Collections.Generic;

namespace Traceback.Core
{
    public static class ContentLoader
    {
        public static ContentDb Load(string json)
        {
            if (json == null)
            {
                throw new ArgumentNullException("json");
            }

            JsonNode root;
            try
            {
                root = Json.Parse(json);
            }
            catch (JsonException ex)
            {
                throw new ContentException("Invalid JSON: " + ex.Message);
            }

            if (root.Kind != JsonKind.Object)
            {
                throw Mismatch("root", JsonKind.Object, root.Kind);
            }

            int schemaVersion = ReadInt(root, "schemaVersion", "");
            if (schemaVersion != 1)
            {
                throw new ContentException("schemaVersion: unsupported value " + schemaVersion + " (expected 1)");
            }

            RulesDef rules = ReadRules(root);
            List<CardDef> cards = ReadCards(root);
            List<EnemyDef> enemies = ReadEnemies(root);
            List<NodeDef> nodes = ReadNodes(root);
            string startNode = ReadString(root, "startNode", "");
            List<string> starterDeck = ReadStringArray(root, "starterDeck", "");
            List<string> rewardPool = ReadStringArray(root, "rewardPool", "");

            return new ContentDb(schemaVersion, rules, cards, enemies, nodes, startNode, starterDeck, rewardPool);
        }

        private static RulesDef ReadRules(JsonNode root)
        {
            JsonNode rules = Child(root, "rules", "", JsonKind.Object);
            return new RulesDef(
                ReadInt(rules, "startIntegrity", "rules"),
                ReadInt(rules, "traceMax", "rules"),
                ReadInt(rules, "baseEndTurnTrace", "rules"),
                ReadInt(rules, "turnBandwidth", "rules"),
                ReadInt(rules, "bandwidthCap", "rules"),
                ReadInt(rules, "drawPerTurn", "rules"),
                ReadInt(rules, "handCap", "rules"),
                ReadInt(rules, "rewardHeal", "rules"),
                ReadInt(rules, "rewardChoiceCount", "rules"));
        }

        private static List<CardDef> ReadCards(JsonNode root)
        {
            JsonNode arr = Child(root, "cards", "", JsonKind.Array);
            var cards = new List<CardDef>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < arr.Count; i++)
            {
                string p = Index("cards", i);
                JsonNode node = Element(arr, i, p, JsonKind.Object);
                string id = ReadString(node, "id", p);
                CheckUnique(seen, id, Join(p, "id"));
                string nameKey = ReadString(node, "nameKey", p);
                int cost = ReadInt(node, "cost", p);
                List<EffectDef> effects = ReadEffects(node, p);
                int trace = ReadInt(node, "trace", p);
                cards.Add(new CardDef(id, nameKey, cost, effects, trace));
            }

            return cards;
        }

        private static List<EffectDef> ReadEffects(JsonNode card, string cardPath)
        {
            string path = Join(cardPath, "effects");
            JsonNode arr = Child(card, "effects", cardPath, JsonKind.Array);
            var effects = new List<EffectDef>();
            for (int i = 0; i < arr.Count; i++)
            {
                string p = Index(path, i);
                JsonNode node = Element(arr, i, p, JsonKind.Object);
                string kindText = ReadString(node, "kind", p);
                EffectKind kind;
                switch (kindText)
                {
                    case "damage":
                        kind = EffectKind.Damage;
                        break;
                    case "direct_damage":
                        kind = EffectKind.DirectDamage;
                        break;
                    case "shield":
                        kind = EffectKind.Shield;
                        break;
                    case "draw":
                        kind = EffectKind.Draw;
                        break;
                    case "bandwidth":
                        kind = EffectKind.Bandwidth;
                        break;
                    default:
                        throw new ContentException(Join(p, "kind") + ": unknown effect kind '" + kindText + "'");
                }

                int amount = ReadInt(node, "amount", p);
                effects.Add(new EffectDef(kind, amount));
            }

            return effects;
        }

        private static List<EnemyDef> ReadEnemies(JsonNode root)
        {
            JsonNode arr = Child(root, "enemies", "", JsonKind.Array);
            var enemies = new List<EnemyDef>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < arr.Count; i++)
            {
                string p = Index("enemies", i);
                JsonNode node = Element(arr, i, p, JsonKind.Object);
                string id = ReadString(node, "id", p);
                CheckUnique(seen, id, Join(p, "id"));
                string nameKey = ReadString(node, "nameKey", p);
                int maxIntegrity = ReadInt(node, "maxIntegrity", p);
                List<IntentDef> intents = ReadIntents(node, p);
                enemies.Add(new EnemyDef(id, nameKey, maxIntegrity, intents));
            }

            return enemies;
        }

        private static List<IntentDef> ReadIntents(JsonNode enemy, string enemyPath)
        {
            string path = Join(enemyPath, "intents");
            JsonNode arr = Child(enemy, "intents", enemyPath, JsonKind.Array);
            var intents = new List<IntentDef>();
            for (int i = 0; i < arr.Count; i++)
            {
                string p = Index(path, i);
                JsonNode node = Element(arr, i, p, JsonKind.Object);
                string kindText = ReadString(node, "kind", p);
                IntentKind kind;
                switch (kindText)
                {
                    case "attack":
                        kind = IntentKind.Attack;
                        break;
                    case "shield":
                        kind = IntentKind.Shield;
                        break;
                    case "trace":
                        kind = IntentKind.Trace;
                        break;
                    default:
                        throw new ContentException(Join(p, "kind") + ": unknown intent kind '" + kindText + "'");
                }

                int amount = ReadInt(node, "amount", p);
                intents.Add(new IntentDef(kind, amount));
            }

            return intents;
        }

        private static List<NodeDef> ReadNodes(JsonNode root)
        {
            JsonNode arr = Child(root, "nodes", "", JsonKind.Array);
            var nodes = new List<NodeDef>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < arr.Count; i++)
            {
                string p = Index("nodes", i);
                JsonNode node = Element(arr, i, p, JsonKind.Object);
                string id = ReadString(node, "id", p);
                CheckUnique(seen, id, Join(p, "id"));
                string nameKey = ReadString(node, "nameKey", p);
                string kindText = ReadString(node, "kind", p);
                NodeKind kind;
                switch (kindText)
                {
                    case "start":
                        kind = NodeKind.Start;
                        break;
                    case "branch":
                        kind = NodeKind.Branch;
                        break;
                    case "boss":
                        kind = NodeKind.Boss;
                        break;
                    default:
                        throw new ContentException(Join(p, "kind") + ": unknown node kind '" + kindText + "'");
                }

                string enemy = ReadString(node, "enemy", p);
                List<string> next = ReadStringArray(node, "next", p);
                nodes.Add(new NodeDef(id, nameKey, kind, enemy, next));
            }

            return nodes;
        }

        private static void CheckUnique(HashSet<string> seen, string id, string path)
        {
            if (!seen.Add(id))
            {
                throw new ContentException(path + ": duplicate id '" + id + "'");
            }
        }

        private static string Join(string parentPath, string key)
        {
            return parentPath.Length == 0 ? key : parentPath + "." + key;
        }

        private static string Index(string path, int index)
        {
            return path + "[" + index + "]";
        }

        private static string Label(string path)
        {
            return path.Length == 0 ? "root" : path;
        }

        private static ContentException Mismatch(string path, JsonKind expected, JsonKind actual)
        {
            return new ContentException(
                Label(path) + ": expected " + expected.ToString().ToLowerInvariant()
                + " but found " + actual.ToString().ToLowerInvariant());
        }

        // Returns the child of an object, checking that it exists and has the expected kind.
        private static JsonNode Child(JsonNode parent, string key, string parentPath, JsonKind kind)
        {
            string path = Join(parentPath, key);
            JsonNode value;
            if (!parent.TryGet(key, out value))
            {
                throw new ContentException(path + ": missing required field");
            }

            if (value.Kind != kind)
            {
                throw Mismatch(path, kind, value.Kind);
            }

            return value;
        }

        private static JsonNode Element(JsonNode array, int index, string path, JsonKind kind)
        {
            JsonNode value = array[index];
            if (value.Kind != kind)
            {
                throw Mismatch(path, kind, value.Kind);
            }

            return value;
        }

        private static string ReadString(JsonNode parent, string key, string parentPath)
        {
            return Child(parent, key, parentPath, JsonKind.String).AsString();
        }

        private static int ReadInt(JsonNode parent, string key, string parentPath)
        {
            JsonNode value = Child(parent, key, parentPath, JsonKind.Number);
            try
            {
                return value.AsInt();
            }
            catch (JsonException)
            {
                throw new ContentException(Join(parentPath, key) + ": expected a 32-bit integer but found " + value.NumberText);
            }
        }

        private static List<string> ReadStringArray(JsonNode parent, string key, string parentPath)
        {
            string path = Join(parentPath, key);
            JsonNode arr = Child(parent, key, parentPath, JsonKind.Array);
            var values = new List<string>();
            for (int i = 0; i < arr.Count; i++)
            {
                values.Add(Element(arr, i, Index(path, i), JsonKind.String).AsString());
            }

            return values;
        }
    }
}
