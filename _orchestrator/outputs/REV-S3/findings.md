# REV-S3 findings (S3.T6 save system)

Test run: SaveTests 18/18 passed. tools/CoreTests/bin and obj removed.

## FINDINGS

### F1 | Low | Data integrity (commit, System.IO fallback)
- File: Assets/Traceback/Core/Save/SystemSaveFileSystem.cs:61-62
- Evidence: `File.Delete(destination);` followed by `File.Move(source, destination);`
- Scenario: File.Replace throws an IOException (a FileNotFoundException counts) because the temp source is gone or unreadable. The fallback still copies to .bak and deletes the only good target. Move then throws, SaveStore.Commit deletes .tmp, and no target is left. The old save survives only in .bak, and the new state is lost. The same happens if Move fails after the Delete. This matches the brief's algorithm, but the fallback has no source check and no restore.
- Fix: in ReplaceByCopy, check File.Exists(source) before the Delete, and in a catch around Move restore with File.Copy(backup, destination, true) before rethrowing.

### F2 | Low | Validation order (rule 1 vs rule 3)
- File: Assets/Traceback/Core/Save/SaveCodec.cs:169-170 (read) and :231, :236 (check)
- Evidence: `NodeId = ReadNullableString(combat, "node"),`
- Scenario: the brief's format gives combat "node" and "enemy" as strings, and rule 1 makes a wrong JSON type Malformed. A save with `"node":null` or `"enemy":null` is read as valid. It then fails later as UnknownContent (`c.NodeId == null ||`), so a category-1 defect is reported as category 3.
- Fix: read combat node and enemy with Field(..., JsonKind.String).AsString().

### F3 | Low | Test quality (specific rules not isolated)
- File: Assets/Traceback/Tests/EditMode/SaveTests.cs:268
- Evidence: `s.Combat.Hand.Add(9999);`
- Scenario: this also pushes the hand over rules.HandCap if the hand is full, so the test cannot show that the "pile id not in deck" rule fired (the same LoadError). The InvalidReference list has no test for these rules, so removing them would not fail any test: hand count > HandCap, bandwidth out of range, enemyIntegrity out of range, negative enemyShield, negative trace, combat enemy != node enemy, and pending rewards in a non-reward phase with a valid phase (only the Map case is covered). The brief requires only one test per category, so this is not a brief failure.
- Fix: add one single-mutation case per rule, and use a temporary id outside the deck without growing the hand.

### F4 | Low | Test quality (fallback and ordering untested)
- File: Assets/Traceback/Tests/EditMode/SaveTests.cs:465-485
- Evidence: `Assert.IsTrue(store.Commit(s2).Ok);` (this test only runs the File.Replace success path)
- Scenario: the ReplaceByCopy fallback (PlatformNotSupportedException or IOException) has no test, so F1 is invisible. The tests also have no case where two categories fail together (for example unknown content and an invalid reference, or a bad enum plus version 2) to prove the category order.
- Fix: add a fallback test using a subclass or wrapper that forces the fallback, plus a two-defect ordering test.

## NO FINDING
- (1) The ordering write tmp, then Replace or Move, never writes the target directly. WriteAllText failure, Replace failure and Move failure each delete .tmp and leave the target unchanged. Commit never throws, because null state is caught too. Load with a missing target and a present .bak uses the backup. Load with an invalid target does not fall back (SaveStore.cs:133-147). The only weak spot is F1.
- (2) TryDeserialize wraps everything in try/catch, sets state null first and assigns error on every path. A null db returns Malformed. Parser depth is capped at 256 and duplicate keys are rejected. schemaVersion is checked right after the root-object check (SaveCodec.cs:86), before the other keys. Malformed is raised by ReadState before ContentKnown, which runs before ReferencesValid, so the category order is correct. All listed InvalidReference rules are present (SaveCodec.cs:249-355). The union-equals-deck rule applies only in Combat phase. This is a reasonable reading, since the brief says "in combat". A terminal phase that keeps its last combat is still checked for ids in the deck and for duplicates.
- (3) Root key order matches the brief (SaveCodec.cs:17-42), and so does the combat key order (:50-62). The deck item order is id then template. Seed and rngState are decimal strings, parsed with NumberStyles.None and rejecting a sign and overflow. The JsonNode keeps insertion order, and the writer is compact. The test prefix check `{"schemaVersion":1,"revision":1,"seed":"7","rngState":"7","phase":"map",` and "combat":null pass.
- (4) The round trip copies every combat field with CollectionAssert on pile order, so hand order, IntentIndex, Trace, RngState and Revision are preserved. Text equality after the round trip is asserted (SaveTests.cs:115). The continuation test (:119-161) compares the c4..c6 event strings and the final serialized text. It asserts the events are non-empty and the phase is Combat after c3.
- (5) The other tests are not vacuous. The write-failure tests assert on the target text, the absent .tmp, and a partial tmp from the fake. The commit-sequence test checks target, .bak and no .tmp. The Load tests check Missing, FromBackup, and an invalid target not replaced. The HasActiveRun test covers Map, Victory and Defeat. The System.IO test uses a temp GUID directory with TearDown.
- Interfaces: LoadError, SaveCodec, ISaveFileSystem, SaveResult, LoadResult and SaveStore signatures match the brief. System.IO is used only in SystemSaveFileSystem (UTF-8 without BOM, FileStream with Flush(true)).
