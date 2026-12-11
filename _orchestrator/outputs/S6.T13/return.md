TASK: S6.T13
STATUS: DONE
SUMMARY: Combat "node" and "enemy" are now read as required strings, so null or a wrong type gives Malformed. Added 1 F2 test, 18 single-mutation InvalidReference tests, 4 category-order tests and 2 ReplaceByCopy fallback tests; ReplaceByCopy is now public.
VALIDATION: cd /home/developer/projects/games && set -o pipefail && ~/.dotnet/dotnet test tools/CoreTests/CoreTests.csproj 2>&1 | tail -2 ; echo "exit=$?" -> exit=0
  Passed!  - Failed:     0, Passed:   141, Skipped:     0, Total:   141, Duration: 237 ms - CoreTests.dll (net10.0)
CHECKS:
- F2 fix applied and covered: pass - SaveCodec.cs uses Field(combat,"node"/"enemy",JsonKind.String).AsString(); test Malformed_CombatNodeNullOrEnemyWrongType covers node null, node 5, enemy null, enemy 5.
- every listed InvalidReference rule has its own single-mutation test: pass - 18 InvalidReference_* tests, one per listed rule (existing combined test kept).
- fallback and category-order tests exist and pass: pass - 2 ReplaceByCopy tests, 4 CategoryOrder_* tests.
- all tests pass: pass - 141/141.
FLAGS:
F1 | Decision: bad phase string plus version 2 | Chose: test asserts UnsupportedVersion, because the codec checks the version right after the root parses, before ReadState; codec left unchanged as instructed | Other options: change the codec so Malformed wins (documented order) | If wrong: the test CategoryOrder_UnsupportedVersionComesBeforeBadPhaseMalformed must be flipped together with a codec change
F2 | Decision: extra test CategoryOrder_MalformedBeforeUnknownContent (bad phase plus unknown template gives Malformed) | Chose: add it, tests only | Other options: omit | If wrong: delete the test
F3 | Decision: F1 of the review (restore and source check in ReplaceByCopy) already exists in SystemSaveFileSystem.cs, so only the private-to-public change was made | Chose: change only the modifier | Other options: none | If wrong: n/a
QUESTIONS: none
SUSPECT: none
FILES: Assets/Traceback/Core/Save/SaveCodec.cs (modified); Assets/Traceback/Core/Save/SystemSaveFileSystem.cs (modified, modifier only); Assets/Traceback/Tests/EditMode/SaveTests.cs (modified); _orchestrator/outputs/S6.T13/return.md (new). tools/CoreTests/bin and obj removed.
