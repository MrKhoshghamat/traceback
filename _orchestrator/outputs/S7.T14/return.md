TASK: S7.T14
STATUS: DONE
SUMMARY: Added the Traceback.Tests.PlayMode assembly with 5 PlayMode smoke tests (Victory, Lockdown, Continue from Map/Combat/Reward, New Run confirmation, Persian labels) and tools/run-playmode-tests.sh. All 5 passed on the first Unity batch run (1 run of the 6 allowed), and Edit Mode is still 141/141.
VALIDATION: cd /home/developer/projects/games && python3 -I -c "...Logs/playmode-results.xml..." ; echo "exit=$?" -> exit=0; last lines: "Passed 5 5" / "exit=0". Final counts: Logs/playmode-results.xml result=Passed total=5 passed=5; Logs/editmode-results.xml result=Passed total=141 passed=141.
CHECKS:
- 5 PlayMode tests exist and pass in batch mode: pass - 5/5 passed.
- Edit Mode still 141/141: pass - re-run once, 141 passed.
- Game-code changes minimal and flagged: pass - no game code was changed.
FLAGS:
F1 | Decision: Unity modified the tracked file Assets/Traceback/Content/Resources/Fonts/TracebackFont.asset while running (not edited by me) | Chose: left it as is | Other options: git checkout it | If wrong: revert it with git checkout before committing.
F2 | Decision: Unity generated untracked ProjectSettings/SceneTemplateSettings.json and .meta files for the new folder | Chose: left in place | Other options: delete | If wrong: delete or ignore them.
F3 | Decision: Persian test also calls SetLanguage("en") then SetLanguage("fa") and walks all 3 tutorial pages via the Next button's onClick; AssertTexts calls ForceMeshUpdate() on each active TMP_Text to trigger glyph warnings | Chose: extras beyond the brief | Other options: only preset "fa" | If wrong: remove those lines.
F4 | Decision: Tests clear env var TRACEBACK_SEED during the test and restore it in teardown | Chose: yes so the PlayerPrefs seed applies | Other options: leave | If wrong: seed could be overridden by the environment.
F5 | Decision: "App restart" destroys GameApp, UiRoot and EventSystem objects, then reloads the scene via SceneManager.LoadScene | Chose: as the brief says.
QUESTIONS: none
SUSPECT: none
FILES: Assets/Traceback/Tests/PlayMode/Traceback.Tests.PlayMode.asmdef; Assets/Traceback/Tests/PlayMode/SmokeTests.cs (plus Unity-generated .meta files); tools/run-playmode-tests.sh; _orchestrator/outputs/S7.T14/return.md. Logs/ left in place (git-ignored). No temporary files kept.
