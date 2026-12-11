TASK: S5.T12
STATUS: DONE
SUMMARY: README.md was written at the repository root with all requested sections, in order. Every path, menu and number was taken from the repository files, and the Unity side is marked as not compiled, opened or run.
VALIDATION: cd /home/developer/projects/games && test -f README.md && grep -q "6000.3.30f1" README.md && grep -q "traceback_run.json" README.md && grep -q "TRACEBACK_SEED" README.md && ! grep -niE "$ATTRIBUTION_PATTERN" README.md ; echo "exit=$?" -> exit 0, output: "exit=0" (no other output). Also run: dotnet test tools/CoreTests/CoreTests.csproj -> exit 0, last line "Passed!  - Failed:     0, Passed:   116, Skipped:     0, Total:   116, Duration: 217 ms - CoreTests.dll (net10.0)". Also run: dotnet test ... --filter "FullyQualifiedName~SimulationTests" -> exit 0, last lines "Passed: 5" and "Total time: 0.8023 Seconds"; its seed-4 command list equals the README block.
CHECKS:
- pass - title and 2-3 sentence premise present (section 1).
- pass - Status lists the core test count (116, from running the command) and each unexecuted item with a maintainer step.
- pass - Requirements, Open and run, Tests (dotnet and Unity batch command with result paths, one line per test file), Android build, Project layout, Content and localization, Rules summary, Saves, Determinism and seed reproduction, Known limitations and Credits sections are all present in order.
- pass - every path and menu named exists: Traceback/Setup Project, Traceback/Build Android APK (Development), Traceback/Dev/Set Seed Override..., Traceback/Dev/Delete Saved Run, Traceback/Dev/Open Save Folder, the Scenes, Content, Fonts, Editor, tools and Packages files.
- pass - the reproducible command list (35 lines, seed 4, node.glass_archive) is copied by script from _orchestrator/outputs/S3.T7/simulation-log.txt; the README block equals the log lines exactly, and a rerun of the simulation test prints the same list.
- pass - no attribution names: the attribution grep finds nothing.
- pass - Unity version 6000.3.30f1 is marked NOT verified.
- pass - Unity Edit Mode, Editor play-through, Continue from Map/Combat/Reward, 9:16 and 9:20 checks, Android APK build and device run are each marked as not executed with a maintainer step.
- pass - Only README.md and this return.md were written. tools/CoreTests/bin and obj were removed after the test runs.
FLAGS:
F1 | Decision: The brief's Known limitations text says a null combat node or enemy is "reported as Malformed rather than UnknownContent". The review (_orchestrator/outputs/REV-S3/findings.md, F2) and the code (SaveCodec.cs ReadNullableString, validation check) show the reverse: the null is read as valid and fails later as UnknownContent. | Chose: the code behavior, stated as "read as valid and reported as UnknownContent, not Malformed". | Other options: copy the brief's wording. | If wrong: edit one bullet in Known limitations.
F2 | Decision: The brief names "the remaining Low items" without listing them all. Chose: list all four REV-S3 Low items (F1 to F4), each re-checked in the code, as still open. | Other options: list only the two the brief named (fallback test, two-defect order). | If wrong: remove F1 and F3 from Known limitations.
F3 | Decision: Typical save locations (Android, Windows, macOS, Linux) are not in the repository. Chose: give Unity's default pattern for company and product "Traceback", marked "not verified". | Other options: leave the list out. | If wrong: delete the four location bullets.
F4 | Decision: The Android path line for saves says "the app's data folder for com.traceback.game". The exact path is not in the files. Chose: keep the line and mark it as unverified. | If wrong: delete the Android bullet.
F5 | Decision: The README says to set TRACEBACK_SEED "before the Unity Editor starts". This is inferred from GameApp reading the environment variable; no Unity run confirms it. | Other options: omit the timing. | If wrong: remove the timing clause.
F6 | Decision: The Rules summary includes the full card, enemy and node tables, beyond the minimum requested, because a maintainer needs them to check the content file. | Other options: a shorter list. | If wrong: remove the tables.
F7 | Decision: The "Persian digits are handled by Digits" sentence and the Persian-rendering description are based on Localizer.cs and PersianShaper.cs call sites. Chose: keep them, since the call sites exist. | If wrong: adjust the wording.
QUESTIONS: none
SUSPECT: none
FILES: /home/developer/projects/games/README.md (new); /home/developer/projects/games/_orchestrator/outputs/S5.T12/return.md (new). Temporary: tools/CoreTests/bin and tools/CoreTests/obj were created by the test runs and removed.
