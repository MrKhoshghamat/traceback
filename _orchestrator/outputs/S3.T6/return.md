TASK: S3.T6
STATUS: DONE
SUMMARY: Added the versioned save system in Assets/Traceback/Core/Save (LoadError, SaveCodec, ISaveFileSystem, SystemSaveFileSystem, SaveResult, LoadResult, SaveStore) with the exact interfaces and save format. SaveTests.cs adds 19 tests (in-memory fake with write/replace/move failure switches, mid-combat continuation, and a real temp-directory test); the full suite passes (115 tests).
VALIDATION: cd /home/developer/projects/games && set -o pipefail && ~/.dotnet/dotnet test tools/CoreTests/CoreTests.csproj 2>&1 | tail -3 ; echo "exit=$?" ; ! grep -rnE "UnityEngine|System.Random|DateTime.Now" Assets/Traceback/Core ; echo "pure=$?"
  exit=0, pure=0
  Passed!  - Failed:     0, Passed:   115, Skipped:     0, Total:   115, Duration: 206 ms - CoreTests.dll (net10.0)
CHECKS:
  INTERFACES and SAVE FORMAT exact: pass - key order and types as specified; fresh-run prefix test matches the example; System.IO only in SystemSaveFileSystem.cs.
  every VALIDATION RULE category has a passing test: pass - Malformed (11 inputs), UnsupportedVersion, UnknownContent (7 cases), InvalidReference (13 cases).
  write-failure tests prove the previous file is unchanged: pass - WriteAllText and Replace throws; target equals Serialize(S1), no .tmp left (the fake leaves a partial .tmp on write failure).
  all suites pass: pass - 115/115.
FLAGS:
  F1 | Decision: for phase Victory/Defeat with a non-null combat, the combat fields are range/reference checked but the piles need not cover the whole deck (only phase Combat requires union == deck ids) | Chose: lenient for terminal phases | Other options: require the union rule always | If wrong: a finished run saved with a partial combat would be rejected as InvalidReference
  F2 | Decision: when the target exists but cannot be read (IO exception), or any unexpected exception occurs in Load | Chose: LoadError.Malformed | Other options: a new error code (not allowed by INTERFACES) | If wrong: the app shows a "corrupt save" message for an unreadable file
  F3 | Decision: Serialize always writes CoreInfo.SaveSchemaVersion (not state.SchemaVersion); Deserialize sets SchemaVersion to the same constant; a null ContentDb in TryDeserialize gives Malformed | Chose: as stated | Other options: serialize state.SchemaVersion | If wrong: only matters for states built with a different SchemaVersion
  F4 | Decision: Commit also catches failures of Serialize (e.g. null state) and returns a failed SaveResult | Chose: catch, never throw | Other options: let step 1 throw | If wrong: none, matches "never throw"
  F5 | Decision: when the target is missing and the backup is invalid, LoadResult carries the error with FromBackup true | Chose: that | Other options: FromBackup false | If wrong: the app may mislabel the source in a message
QUESTIONS: none
SUSPECT: none
FILES:
  Assets/Traceback/Core/Save/LoadError.cs, SaveCodec.cs, ISaveFileSystem.cs, SystemSaveFileSystem.cs, SaveResult.cs, LoadResult.cs, SaveStore.cs
  Assets/Traceback/Tests/EditMode/SaveTests.cs
  _orchestrator/outputs/S3.T6/return.md
  tools/CoreTests/bin and obj removed (none kept).
