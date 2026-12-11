using System;
using System.Collections.Generic;
using System.Globalization;

namespace Traceback.Core
{
    public static class SaveCodec
    {
        public static string Serialize(RunState state)
        {
            if (state == null)
            {
                throw new ArgumentNullException("state");
            }

            JsonNode root = JsonNode.Obj();
            root.Set("schemaVersion", JsonNode.Num(CoreInfo.SaveSchemaVersion));
            root.Set("revision", JsonNode.Num(state.Revision));
            root.Set("seed", JsonNode.Str(state.Seed.ToString(CultureInfo.InvariantCulture)));
            root.Set("rngState", JsonNode.Str(state.RngState.ToString(CultureInfo.InvariantCulture)));
            root.Set("phase", JsonNode.Str(PhaseToString(state.Phase)));
            root.Set("defeatReason", JsonNode.Str(ReasonToString(state.DefeatReason)));
            root.Set("playerIntegrity", JsonNode.Num(state.PlayerIntegrity));
            root.Set("playerMaxIntegrity", JsonNode.Num(state.PlayerMaxIntegrity));

            JsonNode deck = JsonNode.Arr();
            foreach (CardInstance card in state.Deck)
            {
                deck.Add(JsonNode.Obj()
                    .Set("id", JsonNode.Num(card.InstanceId))
                    .Set("template", JsonNode.Str(card.TemplateId)));
            }

            root.Set("deck", deck);
            root.Set("nextInstanceId", JsonNode.Num(state.NextInstanceId));
            root.Set("currentNode", NullableString(state.CurrentNodeId));
            root.Set("completedNodes", StringArray(state.CompletedNodeIds));
            root.Set("chosenBranch", NullableString(state.ChosenBranchId));
            root.Set("pendingRewards", StringArray(state.PendingRewards));
            root.Set("tutorialSeen", JsonNode.Bool(state.TutorialSeen));

            CombatState c = state.Combat;
            if (c == null)
            {
                root.Set("combat", JsonNode.Null());
            }
            else
            {
                root.Set("combat", JsonNode.Obj()
                    .Set("node", NullableString(c.NodeId))
                    .Set("enemy", NullableString(c.EnemyId))
                    .Set("enemyIntegrity", JsonNode.Num(c.EnemyIntegrity))
                    .Set("enemyMaxIntegrity", JsonNode.Num(c.EnemyMaxIntegrity))
                    .Set("enemyShield", JsonNode.Num(c.EnemyShield))
                    .Set("intentIndex", JsonNode.Num(c.IntentIndex))
                    .Set("playerShield", JsonNode.Num(c.PlayerShield))
                    .Set("bandwidth", JsonNode.Num(c.Bandwidth))
                    .Set("trace", JsonNode.Num(c.Trace))
                    .Set("turn", JsonNode.Num(c.Turn))
                    .Set("drawPile", IntArray(c.DrawPile))
                    .Set("hand", IntArray(c.Hand))
                    .Set("discardPile", IntArray(c.DiscardPile)));
            }

            return Json.Write(root);
        }

        public static bool TryDeserialize(string json, ContentDb db, out RunState state, out LoadError error)
        {
            state = null;
            try
            {
                if (string.IsNullOrEmpty(json))
                {
                    error = LoadError.Malformed;
                    return false;
                }

                JsonNode root = Json.Parse(json);
                if (root.Kind != JsonKind.Object)
                {
                    error = LoadError.Malformed;
                    return false;
                }

                if (Field(root, "schemaVersion", JsonKind.Number).AsInt() != CoreInfo.SaveSchemaVersion)
                {
                    error = LoadError.UnsupportedVersion;
                    return false;
                }

                RunState parsed = ReadState(root);

                if (db == null)
                {
                    error = LoadError.Malformed;
                    return false;
                }

                if (!ContentKnown(parsed, db))
                {
                    error = LoadError.UnknownContent;
                    return false;
                }

                if (!ReferencesValid(parsed, db))
                {
                    error = LoadError.InvalidReference;
                    return false;
                }

                state = parsed;
                error = LoadError.None;
                return true;
            }
            catch (Exception)
            {
                state = null;
                error = LoadError.Malformed;
                return false;
            }
        }

        private static RunState ReadState(JsonNode root)
        {
            var s = new RunState();
            s.SchemaVersion = CoreInfo.SaveSchemaVersion;
            s.Revision = Field(root, "revision", JsonKind.Number).AsInt();
            s.Seed = ParseUlong(Field(root, "seed", JsonKind.String).AsString());
            s.RngState = ParseUlong(Field(root, "rngState", JsonKind.String).AsString());
            s.Phase = ParsePhase(Field(root, "phase", JsonKind.String).AsString());
            s.DefeatReason = ParseReason(Field(root, "defeatReason", JsonKind.String).AsString());
            s.PlayerIntegrity = Field(root, "playerIntegrity", JsonKind.Number).AsInt();
            s.PlayerMaxIntegrity = Field(root, "playerMaxIntegrity", JsonKind.Number).AsInt();

            foreach (JsonNode item in Field(root, "deck", JsonKind.Array).Items)
            {
                if (item.Kind != JsonKind.Object)
                {
                    throw new FormatException("deck entry");
                }

                s.Deck.Add(new CardInstance(
                    Field(item, "id", JsonKind.Number).AsInt(),
                    Field(item, "template", JsonKind.String).AsString()));
            }

            s.NextInstanceId = Field(root, "nextInstanceId", JsonKind.Number).AsInt();
            s.CurrentNodeId = ReadNullableString(root, "currentNode");
            s.CompletedNodeIds = ReadStrings(Field(root, "completedNodes", JsonKind.Array));
            s.ChosenBranchId = ReadNullableString(root, "chosenBranch");
            s.PendingRewards = ReadStrings(Field(root, "pendingRewards", JsonKind.Array));
            s.TutorialSeen = Field(root, "tutorialSeen", JsonKind.Bool).AsBool();

            JsonNode combat;
            if (!root.TryGet("combat", out combat))
            {
                throw new FormatException("combat missing");
            }

            if (combat.Kind == JsonKind.Null)
            {
                s.Combat = null;
            }
            else if (combat.Kind == JsonKind.Object)
            {
                s.Combat = new CombatState
                {
                    NodeId = Field(combat, "node", JsonKind.String).AsString(),
                    EnemyId = Field(combat, "enemy", JsonKind.String).AsString(),
                    EnemyIntegrity = Field(combat, "enemyIntegrity", JsonKind.Number).AsInt(),
                    EnemyMaxIntegrity = Field(combat, "enemyMaxIntegrity", JsonKind.Number).AsInt(),
                    EnemyShield = Field(combat, "enemyShield", JsonKind.Number).AsInt(),
                    IntentIndex = Field(combat, "intentIndex", JsonKind.Number).AsInt(),
                    PlayerShield = Field(combat, "playerShield", JsonKind.Number).AsInt(),
                    Bandwidth = Field(combat, "bandwidth", JsonKind.Number).AsInt(),
                    Trace = Field(combat, "trace", JsonKind.Number).AsInt(),
                    Turn = Field(combat, "turn", JsonKind.Number).AsInt(),
                    DrawPile = ReadInts(Field(combat, "drawPile", JsonKind.Array)),
                    Hand = ReadInts(Field(combat, "hand", JsonKind.Array)),
                    DiscardPile = ReadInts(Field(combat, "discardPile", JsonKind.Array))
                };
            }
            else
            {
                throw new FormatException("combat type");
            }

            return s;
        }

        private static bool ContentKnown(RunState s, ContentDb db)
        {
            foreach (CardInstance card in s.Deck)
            {
                if (card.TemplateId == null || !db.Cards.ContainsKey(card.TemplateId))
                {
                    return false;
                }
            }

            foreach (string reward in s.PendingRewards)
            {
                if (!db.Cards.ContainsKey(reward))
                {
                    return false;
                }
            }

            if (s.CurrentNodeId != null && !db.Nodes.ContainsKey(s.CurrentNodeId))
            {
                return false;
            }

            foreach (string node in s.CompletedNodeIds)
            {
                if (!db.Nodes.ContainsKey(node))
                {
                    return false;
                }
            }

            if (s.ChosenBranchId != null && !db.Nodes.ContainsKey(s.ChosenBranchId))
            {
                return false;
            }

            CombatState c = s.Combat;
            if (c != null)
            {
                if (c.NodeId == null || !db.Nodes.ContainsKey(c.NodeId))
                {
                    return false;
                }

                if (c.EnemyId == null || !db.Enemies.ContainsKey(c.EnemyId))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool ReferencesValid(RunState s, ContentDb db)
        {
            RulesDef rules = db.Rules;

            var deckIds = new HashSet<int>();
            int maxId = 0;
            foreach (CardInstance card in s.Deck)
            {
                if (!deckIds.Add(card.InstanceId))
                {
                    return false;
                }

                if (card.InstanceId > maxId)
                {
                    maxId = card.InstanceId;
                }
            }

            if (s.NextInstanceId <= maxId)
            {
                return false;
            }

            if (s.PlayerIntegrity < 0 || s.PlayerIntegrity > s.PlayerMaxIntegrity)
            {
                return false;
            }

            bool terminal = s.Phase == RunPhase.Victory || s.Phase == RunPhase.Defeat;
            if (s.Phase == RunPhase.Combat && s.Combat == null)
            {
                return false;
            }

            if (!terminal && s.Phase != RunPhase.Combat && s.Combat != null)
            {
                return false;
            }

            if (s.Phase == RunPhase.Reward)
            {
                if (s.PendingRewards.Count != rules.RewardChoiceCount)
                {
                    return false;
                }
            }
            else if (s.PendingRewards.Count != 0)
            {
                return false;
            }

            CombatState c = s.Combat;
            if (c == null)
            {
                return true;
            }

            EnemyDef enemy = db.Enemies[c.EnemyId];
            if (db.Nodes[c.NodeId].EnemyId != c.EnemyId)
            {
                return false;
            }

            if (c.Trace < 0 || c.Trace > rules.TraceMax)
            {
                return false;
            }

            if (c.EnemyIntegrity < 0 || c.EnemyIntegrity > c.EnemyMaxIntegrity)
            {
                return false;
            }

            if (c.IntentIndex < 0 || c.IntentIndex >= enemy.Intents.Count)
            {
                return false;
            }

            if (c.Bandwidth < 0 || c.Bandwidth > rules.BandwidthCap)
            {
                return false;
            }

            if (c.EnemyShield < 0 || c.PlayerShield < 0)
            {
                return false;
            }

            if (c.Hand.Count > rules.HandCap)
            {
                return false;
            }

            var seen = new HashSet<int>();
            foreach (List<int> pile in new[] { c.DrawPile, c.Hand, c.DiscardPile })
            {
                foreach (int id in pile)
                {
                    if (!deckIds.Contains(id) || !seen.Add(id))
                    {
                        return false;
                    }
                }
            }

            // A finished run may keep its last combat; only a live combat must account for the whole deck.
            if (s.Phase == RunPhase.Combat && seen.Count != deckIds.Count)
            {
                return false;
            }

            return true;
        }

        private static JsonNode Field(JsonNode obj, string key, JsonKind kind)
        {
            JsonNode value;
            if (!obj.TryGet(key, out value) || value.Kind != kind)
            {
                throw new FormatException("bad field " + key);
            }

            return value;
        }

        private static string ReadNullableString(JsonNode obj, string key)
        {
            JsonNode value;
            if (!obj.TryGet(key, out value))
            {
                throw new FormatException("missing " + key);
            }

            if (value.Kind == JsonKind.Null)
            {
                return null;
            }

            if (value.Kind != JsonKind.String)
            {
                throw new FormatException("bad field " + key);
            }

            return value.AsString();
        }

        private static List<string> ReadStrings(JsonNode array)
        {
            var list = new List<string>();
            foreach (JsonNode item in array.Items)
            {
                if (item.Kind != JsonKind.String)
                {
                    throw new FormatException("string expected");
                }

                list.Add(item.AsString());
            }

            return list;
        }

        private static List<int> ReadInts(JsonNode array)
        {
            var list = new List<int>();
            foreach (JsonNode item in array.Items)
            {
                if (item.Kind != JsonKind.Number)
                {
                    throw new FormatException("number expected");
                }

                list.Add(item.AsInt());
            }

            return list;
        }

        private static ulong ParseUlong(string text)
        {
            ulong value;
            if (!ulong.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value))
            {
                throw new FormatException("bad ulong");
            }

            return value;
        }

        private static JsonNode NullableString(string value)
        {
            return value == null ? JsonNode.Null() : JsonNode.Str(value);
        }

        private static JsonNode StringArray(List<string> values)
        {
            JsonNode arr = JsonNode.Arr();
            foreach (string v in values)
            {
                arr.Add(JsonNode.Str(v));
            }

            return arr;
        }

        private static JsonNode IntArray(List<int> values)
        {
            JsonNode arr = JsonNode.Arr();
            foreach (int v in values)
            {
                arr.Add(JsonNode.Num(v));
            }

            return arr;
        }

        private static string PhaseToString(RunPhase phase)
        {
            switch (phase)
            {
                case RunPhase.Map: return "map";
                case RunPhase.Combat: return "combat";
                case RunPhase.Reward: return "reward";
                case RunPhase.Victory: return "victory";
                case RunPhase.Defeat: return "defeat";
                default: throw new ArgumentOutOfRangeException("phase");
            }
        }

        private static RunPhase ParsePhase(string text)
        {
            switch (text)
            {
                case "map": return RunPhase.Map;
                case "combat": return RunPhase.Combat;
                case "reward": return RunPhase.Reward;
                case "victory": return RunPhase.Victory;
                case "defeat": return RunPhase.Defeat;
                default: throw new FormatException("unknown phase");
            }
        }

        private static string ReasonToString(DefeatReason reason)
        {
            switch (reason)
            {
                case DefeatReason.None: return "none";
                case DefeatReason.IntegrityDepleted: return "integrity_depleted";
                case DefeatReason.Lockdown: return "lockdown";
                default: throw new ArgumentOutOfRangeException("reason");
            }
        }

        private static DefeatReason ParseReason(string text)
        {
            switch (text)
            {
                case "none": return DefeatReason.None;
                case "integrity_depleted": return DefeatReason.IntegrityDepleted;
                case "lockdown": return DefeatReason.Lockdown;
                default: throw new FormatException("unknown defeat reason");
            }
        }
    }
}
