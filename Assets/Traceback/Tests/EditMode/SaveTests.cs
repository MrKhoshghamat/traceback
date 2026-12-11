using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Traceback.Core;

namespace Traceback.Tests
{
    [TestFixture]
    public class SaveTests
    {
        private const string Target = "slot/traceback_run.json";
        private const string Tmp = "slot/traceback_run.json.tmp";
        private const string Bak = "slot/traceback_run.json.bak";

        private sealed class FakeFileSystem : ISaveFileSystem
        {
            public readonly Dictionary<string, string> Files = new Dictionary<string, string>();
            public bool ThrowOnWrite;
            public bool ThrowOnReplace;
            public bool ThrowOnMove;

            public bool Exists(string path)
            {
                return Files.ContainsKey(path);
            }

            public string ReadAllText(string path)
            {
                string text;
                if (!Files.TryGetValue(path, out text))
                {
                    throw new FileNotFoundException(path);
                }

                return text;
            }

            public void WriteAllText(string path, string text)
            {
                if (ThrowOnWrite)
                {
                    // A failed write may leave a partial temp file behind.
                    Files[path] = text.Substring(0, text.Length / 2);
                    throw new IOException("disk full");
                }

                Files[path] = text;
            }

            public void Replace(string source, string destination, string backup)
            {
                if (ThrowOnReplace)
                {
                    throw new IOException("replace failed");
                }

                Files[backup] = Files[destination];
                Files[destination] = Files[source];
                Files.Remove(source);
            }

            public void Move(string source, string destination)
            {
                if (ThrowOnMove)
                {
                    throw new IOException("move failed");
                }

                Files[destination] = Files[source];
                Files.Remove(source);
            }

            public void Delete(string path)
            {
                Files.Remove(path);
            }
        }

        private string _tempDir;

        [TearDown]
        public void TearDown()
        {
            if (_tempDir != null && Directory.Exists(_tempDir))
            {
                Directory.Delete(_tempDir, true);
            }

            _tempDir = null;
        }

        [Test]
        public void Serialize_FreshRunHasExpectedPrefix()
        {
            ContentDb db = LoadDb();
            string json = SaveCodec.Serialize(Started(db, 7UL));

            StringAssert.StartsWith("{\"schemaVersion\":1,\"revision\":1,\"seed\":\"7\",\"rngState\":\"7\",\"phase\":\"map\",", json);
            StringAssert.Contains("\"combat\":null", json);
        }

        [Test]
        public void RoundTrip_MidCombatKeepsEveryField()
        {
            ContentDb db = LoadDb();
            RunState state = Succeeded(RunEngine.Execute(db, Started(db, 7UL), new SelectNode(1, "node.relay_gate")));
            state = Succeeded(RunEngine.Execute(db, state, NextCombatCommand(db, state)));
            string text = SaveCodec.Serialize(state);

            RunState loaded = Load(text, db);

            Assert.AreEqual(RunPhase.Combat, loaded.Phase);
            AssertSameState(state, loaded);
            Assert.AreEqual(text, SaveCodec.Serialize(loaded));
        }

        [Test]
        public void MidCombat_ContinuingFromLoadedStateMatchesStraightRun()
        {
            ContentDb db = LoadDb();

            RunState a = Started(db, 7UL);
            var eventsA = new List<string>();
            for (int i = 0; i < 6; i++)
            {
                CommandResult r = RunEngine.Execute(db, a, NextCommand(db, a));
                a = Succeeded(r);
                if (i >= 3)
                {
                    foreach (GameEvent e in r.Events)
                    {
                        eventsA.Add(e.ToString());
                    }
                }
            }

            RunState b = Started(db, 7UL);
            for (int i = 0; i < 3; i++)
            {
                b = Succeeded(RunEngine.Execute(db, b, NextCommand(db, b)));
            }

            Assert.AreEqual(RunPhase.Combat, b.Phase);
            b = Load(SaveCodec.Serialize(b), db);

            var eventsB = new List<string>();
            for (int i = 3; i < 6; i++)
            {
                CommandResult r = RunEngine.Execute(db, b, NextCommand(db, b));
                b = Succeeded(r);
                foreach (GameEvent e in r.Events)
                {
                    eventsB.Add(e.ToString());
                }
            }

            Assert.IsNotEmpty(eventsA);
            CollectionAssert.AreEqual(eventsA, eventsB);
            Assert.AreEqual(SaveCodec.Serialize(a), SaveCodec.Serialize(b));
        }

        [Test]
        public void RewardPhase_PersistsPendingRewardsInOrder()
        {
            ContentDb db = LoadDb();
            RunState state = Succeeded(RunEngine.Execute(db, Started(db, 7UL), new SelectNode(1, "node.relay_gate")));
            state = Succeeded(WinCurrentCombat(db, state));
            Assert.AreEqual(RunPhase.Reward, state.Phase);
            Assert.AreEqual(3, state.PendingRewards.Count);

            RunState loaded = Load(SaveCodec.Serialize(state), db);

            Assert.AreEqual(RunPhase.Reward, loaded.Phase);
            CollectionAssert.AreEqual(state.PendingRewards, loaded.PendingRewards);
            Assert.AreEqual(SaveCodec.Serialize(state), SaveCodec.Serialize(loaded));
        }

        [Test]
        public void Malformed_InputsGiveMalformedAndDoNotThrow()
        {
            ContentDb db = LoadDb();
            string valid = SaveCodec.Serialize(Started(db, 7UL));

            string[] inputs =
            {
                null,
                "",
                "{",
                "[]",
                valid.Replace("\"deck\":", "\"decx\":"),
                valid.Replace("\"phase\":\"map\"", "\"phase\":\"dancing\""),
                valid.Replace("\"seed\":\"7\"", "\"seed\":\"-1\""),
                valid.Replace("\"seed\":\"7\"", "\"seed\":7"),
                valid.Replace("\"rngState\":\"7\"", "\"rngState\":\"18446744073709551616\""),
                valid.Replace("\"defeatReason\":\"none\"", "\"defeatReason\":\"oops\""),
                valid.Replace("\"tutorialSeen\":false", "\"tutorialSeen\":0")
            };

            foreach (string input in inputs)
            {
                RunState state;
                LoadError error;
                bool ok = false;
                Assert.DoesNotThrow(() => ok = SaveCodec.TryDeserialize(input, db, out state, out error), input);
                ok = SaveCodec.TryDeserialize(input, db, out state, out error);
                Assert.IsFalse(ok, input);
                Assert.AreEqual(LoadError.Malformed, error, input);
                Assert.IsNull(state, input);
            }
        }

        [Test]
        public void UnsupportedVersion_IsCheckedBeforeOtherKeys()
        {
            ContentDb db = LoadDb();
            string valid = SaveCodec.Serialize(Started(db, 7UL));

            AssertError(valid.Replace("\"schemaVersion\":1", "\"schemaVersion\":2"), db, LoadError.UnsupportedVersion);
            AssertError("{\"schemaVersion\":2}", db, LoadError.UnsupportedVersion);
        }

        [Test]
        public void UnknownContent_IsReported()
        {
            ContentDb db = LoadDb();

            RunState s = Started(db, 7UL);
            s.Deck[0] = new CardInstance(s.Deck[0].InstanceId, "card.nope");
            AssertError(SaveCodec.Serialize(s), db, LoadError.UnknownContent);

            s = Started(db, 7UL);
            s.CurrentNodeId = "node.nope";
            AssertError(SaveCodec.Serialize(s), db, LoadError.UnknownContent);

            s = Started(db, 7UL);
            s.CompletedNodeIds.Add("node.nope");
            AssertError(SaveCodec.Serialize(s), db, LoadError.UnknownContent);

            s = Started(db, 7UL);
            s.ChosenBranchId = "node.nope";
            AssertError(SaveCodec.Serialize(s), db, LoadError.UnknownContent);

            s = InCombat(db);
            s.Combat.EnemyId = "enemy.nope";
            AssertError(SaveCodec.Serialize(s), db, LoadError.UnknownContent);

            s = InCombat(db);
            s.Combat.NodeId = "node.nope";
            AssertError(SaveCodec.Serialize(s), db, LoadError.UnknownContent);
        }

        [Test]
        public void UnknownContent_PendingRewardIsReported()
        {
            ContentDb db = LoadDb();
            RunState s = RewardState(db);
            s.PendingRewards[1] = "card.nope";
            AssertError(SaveCodec.Serialize(s), db, LoadError.UnknownContent);
        }

        [Test]
        public void InvalidReference_IsReported()
        {
            ContentDb db = LoadDb();

            RunState s = InCombat(db);
            s.Combat.Hand.Add(9999);
            AssertError(SaveCodec.Serialize(s), db, LoadError.InvalidReference);

            s = InCombat(db);
            s.Combat.DiscardPile.Add(s.Combat.Hand[0]);
            AssertError(SaveCodec.Serialize(s), db, LoadError.InvalidReference);

            s = InCombat(db);
            s.Deck.Add(new CardInstance(s.Deck[0].InstanceId, s.Deck[0].TemplateId));
            AssertError(SaveCodec.Serialize(s), db, LoadError.InvalidReference);

            s = InCombat(db);
            s.NextInstanceId = 5;
            AssertError(SaveCodec.Serialize(s), db, LoadError.InvalidReference);

            s = InCombat(db);
            s.Combat.DrawPile.RemoveAt(0);
            AssertError(SaveCodec.Serialize(s), db, LoadError.InvalidReference);

            s = InCombat(db);
            s.Combat.Trace = db.Rules.TraceMax + 1;
            AssertError(SaveCodec.Serialize(s), db, LoadError.InvalidReference);

            s = InCombat(db);
            s.Combat.IntentIndex = 99;
            AssertError(SaveCodec.Serialize(s), db, LoadError.InvalidReference);

            s = InCombat(db);
            s.Combat.PlayerShield = -1;
            AssertError(SaveCodec.Serialize(s), db, LoadError.InvalidReference);

            s = InCombat(db);
            s.PlayerIntegrity = s.PlayerMaxIntegrity + 1;
            AssertError(SaveCodec.Serialize(s), db, LoadError.InvalidReference);

            s = InCombat(db);
            s.Combat = null;
            AssertError(SaveCodec.Serialize(s), db, LoadError.InvalidReference);

            s = Started(db, 7UL);
            s.Combat = InCombat(db).Combat;
            AssertError(SaveCodec.Serialize(s), db, LoadError.InvalidReference);

            s = RewardState(db);
            s.PendingRewards.RemoveAt(0);
            AssertError(SaveCodec.Serialize(s), db, LoadError.InvalidReference);

            s = Started(db, 7UL);
            s.PendingRewards.Add(db.RewardPool[0]);
            AssertError(SaveCodec.Serialize(s), db, LoadError.InvalidReference);
        }

        [Test]
        public void WriteFailure_LeavesPreviousSaveAndNoTempFile()
        {
            ContentDb db = LoadDb();
            RunState s1 = Started(db, 7UL);
            RunState s2 = Succeeded(RunEngine.Execute(db, s1, new SelectNode(1, "node.relay_gate")));

            var fs = new FakeFileSystem();
            var store = new SaveStore(Target, fs);
            Assert.IsTrue(store.Commit(s1).Ok);
            string expected = SaveCodec.Serialize(s1);

            fs.ThrowOnWrite = true;
            SaveResult failed = store.Commit(s2);

            Assert.IsFalse(failed.Ok);
            Assert.IsNotNull(failed.Error);
            Assert.AreEqual(expected, fs.Files[Target]);
            Assert.IsFalse(fs.Files.ContainsKey(Tmp));
            Assert.IsFalse(fs.Files.ContainsKey(Bak));
        }

        [Test]
        public void ReplaceFailure_LeavesPreviousSaveAndNoTempFile()
        {
            ContentDb db = LoadDb();
            RunState s1 = Started(db, 7UL);
            RunState s2 = Succeeded(RunEngine.Execute(db, s1, new SelectNode(1, "node.relay_gate")));

            var fs = new FakeFileSystem();
            var store = new SaveStore(Target, fs);
            Assert.IsTrue(store.Commit(s1).Ok);
            string expected = SaveCodec.Serialize(s1);

            fs.ThrowOnReplace = true;
            SaveResult failed = store.Commit(s2);

            Assert.IsFalse(failed.Ok);
            Assert.AreEqual(expected, fs.Files[Target]);
            Assert.IsFalse(fs.Files.ContainsKey(Tmp));
        }

        [Test]
        public void MoveFailure_OnFirstCommitLeavesNothingBehind()
        {
            ContentDb db = LoadDb();
            var fs = new FakeFileSystem { ThrowOnMove = true };
            var store = new SaveStore(Target, fs);

            SaveResult failed = store.Commit(Started(db, 7UL));

            Assert.IsFalse(failed.Ok);
            Assert.AreEqual(0, fs.Files.Count);
        }

        [Test]
        public void Commit_SequenceCreatesTargetThenBackup()
        {
            ContentDb db = LoadDb();
            RunState s1 = Started(db, 7UL);
            RunState s2 = Succeeded(RunEngine.Execute(db, s1, new SelectNode(1, "node.relay_gate")));
            var fs = new FakeFileSystem();
            var store = new SaveStore(Target, fs);

            Assert.IsTrue(store.Commit(s1).Ok);
            Assert.AreEqual(SaveCodec.Serialize(s1), fs.Files[Target]);
            Assert.IsFalse(fs.Files.ContainsKey(Bak));
            Assert.IsFalse(fs.Files.ContainsKey(Tmp));

            Assert.IsTrue(store.Commit(s2).Ok);
            Assert.AreEqual(SaveCodec.Serialize(s2), fs.Files[Target]);
            Assert.AreEqual(SaveCodec.Serialize(s1), fs.Files[Bak]);
            Assert.IsFalse(fs.Files.ContainsKey(Tmp));
            Assert.AreEqual(Target, store.Path);
        }

        [Test]
        public void Load_MissingTargetAndBackupIsMissing()
        {
            var store = new SaveStore(Target, new FakeFileSystem());

            LoadResult result = store.Load(LoadDb());

            Assert.AreEqual(LoadError.Missing, result.Error);
            Assert.IsNull(result.State);
            Assert.IsFalse(result.FromBackup);
        }

        [Test]
        public void Load_MissingTargetUsesValidBackup()
        {
            ContentDb db = LoadDb();
            var fs = new FakeFileSystem();
            fs.Files[Bak] = SaveCodec.Serialize(Started(db, 7UL));
            var store = new SaveStore(Target, fs);

            LoadResult result = store.Load(db);

            Assert.AreEqual(LoadError.None, result.Error);
            Assert.IsTrue(result.FromBackup);
            Assert.AreEqual(1, result.State.Revision);
        }

        [Test]
        public void Load_InvalidTargetIsReportedNotReplacedByBackup()
        {
            ContentDb db = LoadDb();
            var fs = new FakeFileSystem();
            fs.Files[Target] = "{";
            fs.Files[Bak] = SaveCodec.Serialize(Started(db, 7UL));
            var store = new SaveStore(Target, fs);

            LoadResult result = store.Load(db);

            Assert.AreEqual(LoadError.Malformed, result.Error);
            Assert.IsNull(result.State);
            Assert.IsFalse(result.FromBackup);
            Assert.AreEqual("{", fs.Files[Target]);
        }

        [Test]
        public void HasActiveRun_TrueForMapFalseForTerminalPhases()
        {
            ContentDb db = LoadDb();
            var fs = new FakeFileSystem();
            var store = new SaveStore(Target, fs);
            Assert.IsFalse(store.HasActiveRun(db));

            RunState map = Started(db, 7UL);
            Assert.IsTrue(store.Commit(map).Ok);
            Assert.IsTrue(store.HasActiveRun(db));

            RunState victory = map.Clone();
            victory.Phase = RunPhase.Victory;
            Assert.IsTrue(store.Commit(victory).Ok);
            Assert.IsFalse(store.HasActiveRun(db));

            RunState defeat = map.Clone();
            defeat.Phase = RunPhase.Defeat;
            defeat.DefeatReason = DefeatReason.Lockdown;
            Assert.IsTrue(store.Commit(defeat).Ok);
            Assert.IsFalse(store.HasActiveRun(db));
        }

        [Test]
        public void SystemFileSystem_TwoCommitsProduceTargetAndBackup()
        {
            ContentDb db = LoadDb();
            _tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
            string target = Path.Combine(_tempDir, "traceback_run.json");
            var store = new SaveStore(target, new SystemSaveFileSystem());
            RunState s1 = Started(db, 7UL);
            RunState s2 = Succeeded(RunEngine.Execute(db, s1, new SelectNode(1, "node.relay_gate")));

            Assert.IsTrue(store.Commit(s1).Ok);
            Assert.IsFalse(File.Exists(target + ".bak"));
            Assert.IsTrue(store.Commit(s2).Ok);

            Assert.AreEqual(SaveCodec.Serialize(s2), File.ReadAllText(target));
            Assert.AreEqual(SaveCodec.Serialize(s1), File.ReadAllText(target + ".bak"));
            Assert.IsFalse(File.Exists(target + ".tmp"));
            byte[] bytes = File.ReadAllBytes(target);
            Assert.AreEqual((byte)'{', bytes[0]);
            Assert.AreEqual(LoadError.None, store.Load(db).Error);
        }

        [Test]
        public void Malformed_CombatNodeNullOrEnemyWrongType()
        {
            ContentDb db = LoadDb();
            string json = SaveCodec.Serialize(InCombat(db));
            string nodeValue = "\"node\":\"" + InCombat(db).Combat.NodeId + "\"";
            string enemyValue = "\"enemy\":\"" + InCombat(db).Combat.EnemyId + "\"";
            StringAssert.Contains(nodeValue, json);
            StringAssert.Contains(enemyValue, json);

            AssertError(json.Replace(nodeValue, "\"node\":null"), db, LoadError.Malformed);
            AssertError(json.Replace(enemyValue, "\"enemy\":null"), db, LoadError.Malformed);
            AssertError(json.Replace(enemyValue, "\"enemy\":5"), db, LoadError.Malformed);
            AssertError(json.Replace(nodeValue, "\"node\":5"), db, LoadError.Malformed);
        }

        [Test]
        public void InvalidReference_PileIdNotInDeck()
        {
            ContentDb db = LoadDb();
            RunState s = InCombat(db);
            Assert.IsNotEmpty(s.Combat.Hand);
            s.Combat.Hand[0] = 9999;
            AssertError(SaveCodec.Serialize(s), db, LoadError.InvalidReference);
        }

        [Test]
        public void InvalidReference_DuplicateDeckInstanceId()
        {
            ContentDb db = LoadDb();
            RunState s = InCombat(db);
            s.Deck.Add(new CardInstance(s.Deck[0].InstanceId, s.Deck[0].TemplateId));
            AssertError(SaveCodec.Serialize(s), db, LoadError.InvalidReference);
        }

        [Test]
        public void InvalidReference_NextInstanceIdNotAboveMaxDeckId()
        {
            ContentDb db = LoadDb();
            RunState s = InCombat(db);
            int max = 0;
            foreach (CardInstance card in s.Deck)
            {
                max = Math.Max(max, card.InstanceId);
            }

            s.NextInstanceId = max;
            AssertError(SaveCodec.Serialize(s), db, LoadError.InvalidReference);
        }

        [Test]
        public void InvalidReference_PileUnionMissingOneDeckId()
        {
            ContentDb db = LoadDb();
            RunState s = InCombat(db);
            Assert.IsNotEmpty(s.Combat.DrawPile);
            s.Combat.DrawPile.RemoveAt(0);
            AssertError(SaveCodec.Serialize(s), db, LoadError.InvalidReference);
        }

        [Test]
        public void InvalidReference_HandOverHandCap()
        {
            ContentDb db = LoadDb();
            RunState s = InCombat(db);
            while (s.Combat.Hand.Count <= db.Rules.HandCap)
            {
                Assert.IsNotEmpty(s.Combat.DrawPile, "not enough cards to exceed the hand cap");
                s.Combat.Hand.Add(s.Combat.DrawPile[0]);
                s.Combat.DrawPile.RemoveAt(0);
            }

            AssertError(SaveCodec.Serialize(s), db, LoadError.InvalidReference);
        }

        [Test]
        public void InvalidReference_PlayerIntegrityAboveMax()
        {
            ContentDb db = LoadDb();
            RunState s = InCombat(db);
            s.PlayerIntegrity = s.PlayerMaxIntegrity + 1;
            AssertError(SaveCodec.Serialize(s), db, LoadError.InvalidReference);
        }

        [Test]
        public void InvalidReference_TraceAboveMax()
        {
            ContentDb db = LoadDb();
            RunState s = InCombat(db);
            s.Combat.Trace = db.Rules.TraceMax + 1;
            AssertError(SaveCodec.Serialize(s), db, LoadError.InvalidReference);
        }

        [Test]
        public void InvalidReference_TraceNegative()
        {
            ContentDb db = LoadDb();
            RunState s = InCombat(db);
            s.Combat.Trace = -1;
            AssertError(SaveCodec.Serialize(s), db, LoadError.InvalidReference);
        }

        [Test]
        public void InvalidReference_EnemyIntegrityAboveMax()
        {
            ContentDb db = LoadDb();
            RunState s = InCombat(db);
            s.Combat.EnemyIntegrity = s.Combat.EnemyMaxIntegrity + 1;
            AssertError(SaveCodec.Serialize(s), db, LoadError.InvalidReference);
        }

        [Test]
        public void InvalidReference_IntentIndexOutOfRange()
        {
            ContentDb db = LoadDb();
            RunState s = InCombat(db);
            s.Combat.IntentIndex = db.Enemies[s.Combat.EnemyId].Intents.Count;
            AssertError(SaveCodec.Serialize(s), db, LoadError.InvalidReference);
        }

        [Test]
        public void InvalidReference_BandwidthAboveCap()
        {
            ContentDb db = LoadDb();
            RunState s = InCombat(db);
            s.Combat.Bandwidth = db.Rules.BandwidthCap + 1;
            AssertError(SaveCodec.Serialize(s), db, LoadError.InvalidReference);
        }

        [Test]
        public void InvalidReference_NegativePlayerShield()
        {
            ContentDb db = LoadDb();
            RunState s = InCombat(db);
            s.Combat.PlayerShield = -1;
            AssertError(SaveCodec.Serialize(s), db, LoadError.InvalidReference);
        }

        [Test]
        public void InvalidReference_NegativeEnemyShield()
        {
            ContentDb db = LoadDb();
            RunState s = InCombat(db);
            s.Combat.EnemyShield = -1;
            AssertError(SaveCodec.Serialize(s), db, LoadError.InvalidReference);
        }

        [Test]
        public void InvalidReference_CombatEnemyDiffersFromNodeEnemy()
        {
            ContentDb db = LoadDb();
            RunState s = InCombat(db);
            string other = null;
            foreach (string id in db.Enemies.Keys)
            {
                if (id != s.Combat.EnemyId)
                {
                    other = id;
                    break;
                }
            }

            Assert.IsNotNull(other, "content needs a second enemy");
            s.Combat.EnemyId = other;
            AssertError(SaveCodec.Serialize(s), db, LoadError.InvalidReference);
        }

        [Test]
        public void InvalidReference_MapPhaseWithPendingRewards()
        {
            ContentDb db = LoadDb();
            RunState s = Started(db, 7UL);
            s.PendingRewards.Add(db.RewardPool[0]);
            AssertError(SaveCodec.Serialize(s), db, LoadError.InvalidReference);
        }

        [Test]
        public void InvalidReference_RewardPhaseWithWrongPendingCount()
        {
            ContentDb db = LoadDb();
            RunState s = RewardState(db);
            Assert.AreEqual(db.Rules.RewardChoiceCount, s.PendingRewards.Count);
            s.PendingRewards.RemoveAt(0);
            AssertError(SaveCodec.Serialize(s), db, LoadError.InvalidReference);
        }

        [Test]
        public void InvalidReference_CombatPhaseWithNullCombat()
        {
            ContentDb db = LoadDb();
            RunState s = InCombat(db);
            s.Combat = null;
            AssertError(SaveCodec.Serialize(s), db, LoadError.InvalidReference);
        }

        [Test]
        public void InvalidReference_MapPhaseWithCombat()
        {
            ContentDb db = LoadDb();
            RunState s = Started(db, 7UL);
            s.Combat = InCombat(db).Combat;
            AssertError(SaveCodec.Serialize(s), db, LoadError.InvalidReference);
        }

        [Test]
        public void CategoryOrder_VersionBeforeUnknownContent()
        {
            ContentDb db = LoadDb();
            RunState s = Started(db, 7UL);
            s.Deck[0] = new CardInstance(s.Deck[0].InstanceId, "card.nope");
            string json = SaveCodec.Serialize(s).Replace("\"schemaVersion\":1", "\"schemaVersion\":2");
            StringAssert.Contains("\"schemaVersion\":2", json);
            AssertError(json, db, LoadError.UnsupportedVersion);
        }

        [Test]
        public void CategoryOrder_UnknownContentBeforeInvalidReference()
        {
            ContentDb db = LoadDb();
            RunState s = InCombat(db);
            s.Deck[0] = new CardInstance(s.Deck[0].InstanceId, "card.nope");
            s.Combat.Trace = db.Rules.TraceMax + 1;
            AssertError(SaveCodec.Serialize(s), db, LoadError.UnknownContent);
        }

        // The codec checks the version right after the root parses, so version 2 wins over a bad phase.
        // The documented order puts Malformed first; the codec differs for this one pair (reported as a flag).
        [Test]
        public void CategoryOrder_UnsupportedVersionComesBeforeBadPhaseMalformed()
        {
            ContentDb db = LoadDb();
            string json = SaveCodec.Serialize(Started(db, 7UL))
                .Replace("\"schemaVersion\":1", "\"schemaVersion\":2")
                .Replace("\"phase\":\"map\"", "\"phase\":\"bogus\"");
            StringAssert.Contains("\"phase\":\"bogus\"", json);
            AssertError(json, db, LoadError.UnsupportedVersion);
        }

        [Test]
        public void CategoryOrder_MalformedBeforeUnknownContent()
        {
            ContentDb db = LoadDb();
            RunState s = Started(db, 7UL);
            s.Deck[0] = new CardInstance(s.Deck[0].InstanceId, "card.nope");
            string json = SaveCodec.Serialize(s).Replace("\"phase\":\"map\"", "\"phase\":\"bogus\"");
            StringAssert.Contains("\"phase\":\"bogus\"", json);
            AssertError(json, db, LoadError.Malformed);
        }

        [Test]
        public void SystemFileSystem_ReplaceByCopyFallbackSwapsFiles()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
            string target = Path.Combine(_tempDir, "t.json");
            string tmp = target + ".tmp";
            string bak = target + ".bak";
            File.WriteAllText(target, "A");
            File.WriteAllText(tmp, "B");

            SystemSaveFileSystem.ReplaceByCopy(tmp, target, bak);

            Assert.AreEqual("B", File.ReadAllText(target));
            Assert.AreEqual("A", File.ReadAllText(bak));
            Assert.IsFalse(File.Exists(tmp));
        }

        [Test]
        public void SystemFileSystem_ReplaceByCopyMissingTempKeepsTarget()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
            string target = Path.Combine(_tempDir, "t.json");
            File.WriteAllText(target, "A");

            Assert.Throws<FileNotFoundException>(() =>
                SystemSaveFileSystem.ReplaceByCopy(target + ".tmp", target, target + ".bak"));

            Assert.AreEqual("A", File.ReadAllText(target));
        }

        // ---- helpers ----

        private static ContentDb LoadDb()
        {
            return ContentLoader.Load(File.ReadAllText(TestPaths.ContentFile("traceback_content.json")));
        }

        private static RunState Started(ContentDb db, ulong seed)
        {
            return Succeeded(RunEngine.StartRun(db, seed));
        }

        private static RunState Succeeded(CommandResult result)
        {
            Assert.IsTrue(result.Ok, "Expected success but got " + result.Error);
            return result.State;
        }

        private static RunState InCombat(ContentDb db)
        {
            RunState state = Succeeded(RunEngine.Execute(db, Started(db, 7UL), new SelectNode(1, "node.relay_gate")));
            return Succeeded(RunEngine.Execute(db, state, NextCombatCommand(db, state)));
        }

        private static RunState RewardState(ContentDb db)
        {
            RunState state = Succeeded(RunEngine.Execute(db, Started(db, 7UL), new SelectNode(1, "node.relay_gate")));
            return Succeeded(WinCurrentCombat(db, state));
        }

        private static CommandResult WinCurrentCombat(ContentDb db, RunState state)
        {
            state.Combat.EnemyIntegrity = 1;
            state.Combat.EnemyShield = 0;
            int spike = 0;
            foreach (CardInstance card in state.Deck)
            {
                if (card.TemplateId == "card.signal_spike")
                {
                    spike = card.InstanceId;
                    break;
                }
            }

            state.Combat.DrawPile.Remove(spike);
            state.Combat.DiscardPile.Remove(spike);
            state.Combat.Hand.Remove(spike);
            state.Combat.Hand.Add(spike);
            return RunEngine.Execute(db, state, new PlayCard(state.Revision, spike));
        }

        // Command chosen only from the state, so identical states get identical commands.
        private static GameCommand NextCommand(ContentDb db, RunState state)
        {
            if (state.Phase == RunPhase.Map)
            {
                return new SelectNode(state.Revision, "node.relay_gate");
            }

            return NextCombatCommand(db, state);
        }

        // Plays the first affordable card in hand, otherwise ends the turn.
        private static GameCommand NextCombatCommand(ContentDb db, RunState state)
        {
            foreach (int id in state.Combat.Hand)
            {
                string template = null;
                foreach (CardInstance card in state.Deck)
                {
                    if (card.InstanceId == id)
                    {
                        template = card.TemplateId;
                    }
                }

                if (db.Cards[template].Cost <= state.Combat.Bandwidth)
                {
                    return new PlayCard(state.Revision, id);
                }
            }

            return new EndTurn(state.Revision);
        }

        private static RunState Load(string text, ContentDb db)
        {
            RunState state;
            LoadError error;
            Assert.IsTrue(SaveCodec.TryDeserialize(text, db, out state, out error), "Load failed: " + error);
            Assert.AreEqual(LoadError.None, error);
            return state;
        }

        private static void AssertError(string text, ContentDb db, LoadError expected)
        {
            RunState state;
            LoadError error;
            bool ok = SaveCodec.TryDeserialize(text, db, out state, out error);
            Assert.IsFalse(ok, text);
            Assert.AreEqual(expected, error, text);
            Assert.IsNull(state);
        }

        private static void AssertSameState(RunState a, RunState b)
        {
            Assert.AreEqual(a.SchemaVersion, b.SchemaVersion);
            Assert.AreEqual(a.Revision, b.Revision);
            Assert.AreEqual(a.Seed, b.Seed);
            Assert.AreEqual(a.RngState, b.RngState);
            Assert.AreEqual(a.Phase, b.Phase);
            Assert.AreEqual(a.DefeatReason, b.DefeatReason);
            Assert.AreEqual(a.PlayerIntegrity, b.PlayerIntegrity);
            Assert.AreEqual(a.PlayerMaxIntegrity, b.PlayerMaxIntegrity);
            Assert.AreEqual(a.Deck.Count, b.Deck.Count);
            for (int i = 0; i < a.Deck.Count; i++)
            {
                Assert.AreEqual(a.Deck[i].InstanceId, b.Deck[i].InstanceId);
                Assert.AreEqual(a.Deck[i].TemplateId, b.Deck[i].TemplateId);
            }

            Assert.AreEqual(a.NextInstanceId, b.NextInstanceId);
            Assert.AreEqual(a.CurrentNodeId, b.CurrentNodeId);
            CollectionAssert.AreEqual(a.CompletedNodeIds, b.CompletedNodeIds);
            Assert.AreEqual(a.ChosenBranchId, b.ChosenBranchId);
            CollectionAssert.AreEqual(a.PendingRewards, b.PendingRewards);
            Assert.AreEqual(a.TutorialSeen, b.TutorialSeen);
            Assert.AreEqual(a.Combat == null, b.Combat == null);
            if (a.Combat != null)
            {
                CombatState x = a.Combat;
                CombatState y = b.Combat;
                Assert.AreEqual(x.NodeId, y.NodeId);
                Assert.AreEqual(x.EnemyId, y.EnemyId);
                Assert.AreEqual(x.EnemyIntegrity, y.EnemyIntegrity);
                Assert.AreEqual(x.EnemyMaxIntegrity, y.EnemyMaxIntegrity);
                Assert.AreEqual(x.EnemyShield, y.EnemyShield);
                Assert.AreEqual(x.IntentIndex, y.IntentIndex);
                Assert.AreEqual(x.PlayerShield, y.PlayerShield);
                Assert.AreEqual(x.Bandwidth, y.Bandwidth);
                Assert.AreEqual(x.Trace, y.Trace);
                Assert.AreEqual(x.Turn, y.Turn);
                CollectionAssert.AreEqual(x.DrawPile, y.DrawPile);
                CollectionAssert.AreEqual(x.Hand, y.Hand);
                CollectionAssert.AreEqual(x.DiscardPile, y.DiscardPile);
            }
        }
    }
}
