TASK: S4.T9
STATUS: DONE
SUMMARY: Wrote the uGUI kit (Theme, Ui, SafeArea, CardView, UiRoot, overlays) and the Main Menu, Map, Reward and Result screens in Assets/Traceback/Presentation/UI/, with the interfaces exactly as specified. Updated the catalog in both languages (D17 and new keys) and added FontCoverageTests, which passes with the other Core tests (116 passed).
VALIDATION: cd /home/developer/projects/games && set -o pipefail && ~/.dotnet/dotnet test tools/CoreTests/CoreTests.csproj 2>&1 | tail -2 ; echo "tests=$?" ; python3 -I _orchestrator/checks/ui_check.py . ; echo "exit=$?" -> tests=0, exit=0
  Passed!  - Failed:     0, Passed:   116, Skipped:     0, Total:   116 ...
  RESULT: PASS
CHECKS:
- INTERFACES exact; every screen implements IScreenView: pass - UiRoot, IScreenView, UiContext, ScreenRegistry, Theme, Ui, CardView written to the listed signatures; MainMenu/Map/Reward/Result implement IScreenView.
- every button wired; stale-token and Busy guards: pass - every handler checks app.IsCurrent(token) && !app.Busy, with token (and Revision) captured in Render/Relocalize; dialogs recapture the token on Relocalize.
- catalog edits in both languages; FontCoverageTests and Core tests pass: pass - the coverage test was also checked to fail on a missing glyph (U+26A0) and the catalog was restored.
- ui_check.py passes: pass.
- NOT compiled (no Unity here): code re-read only.
FLAGS:
F1 | Decision: extra public helper Ui.Recolor(Button, Color) beyond the listed Ui members (needed to highlight the active language button) | Chose: add it | Other options: rebuild buttons on each render | If wrong: delete it and swap button objects
F2 | Decision: Map integrity text key | Chose: ui.map.integrity (added for it; same text as ui.combat.integrity) | Other options: ui.combat.integrity | If wrong: change one key in MapScreen.cs
F3 | Decision: Reward cards in one HStack row (3x300 + spacing fits 1080) | Chose: row, no wrap | Other options: VStack or horizontal scroll | If wrong: only matters if reward count exceeds 3
F4 | Decision: Locked node status uses Theme.Disabled (#3A3F47) text per brief, low contrast on the panel | Chose: follow brief | Other options: TextDim | If wrong: one color line in MapScreen.cs
F5 | Decision: persian wording for new keys (tutorial.bandwidth.body, ui.fatal.content, ui.reward.selected, ui.error.title, ui.combat.loading) | Chose: my own translation | Other options: native review | If wrong: edit catalog values
F6 | Decision: Retry/Yes close the dialog after the action only if no new dialog was opened meanwhile (so a failed retry keeps its new error visible) | Chose: generation check | Other options: close before calling | If wrong: DialogOverlay.OnPrimary
F7 | Decision: ShowScreen closes open confirm/error dialogs; two separate dialog instances (confirm, error) | Chose: yes | Other options: single shared dialog | If wrong: UiRoot.cs
F8 | Decision: uses Unity 6 TMP API textWrappingMode (not obsolete enableWordWrapping) | Chose: textWrappingMode | Other options: enableWordWrapping | If wrong: one line in Ui.Label
QUESTIONS: none
SUSPECT: none
FILES: Assets/Traceback/Presentation/UI/{Theme,Ui,SafeArea,UiContext,IScreenView,ScreenRegistry,CardView,UiRoot,Overlays}.cs; Assets/Traceback/Presentation/UI/Screens/{MainMenuScreen,MapScreen,RewardScreen,ResultScreen}.cs; Assets/Traceback/Tests/EditMode/FontCoverageTests.cs; Assets/Traceback/Content/Resources/traceback_text.json (modified); this return.md. tools/CoreTests/bin and obj removed. Note: git also shows Core/Save/SystemSaveFileSystem.cs and _orchestrator files modified, not by this task.
