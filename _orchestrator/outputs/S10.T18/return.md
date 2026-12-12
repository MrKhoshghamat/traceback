TASK: S10.T18
STATUS: DONE
SUMMARY: The main menu and map are restyled in the neon cyber look, and UiRoot now draws a solid navy layer, the gradient and the grid behind the Screens layer so the grid shows through every screen. Entrance motion (title pop, button and node slide-ins) and the available-node glow pulse are in; PlayMode (18 passed, 4 skipped) and all 4 screenshot tests pass.
VALIDATION: cd /home/developer/projects/games && python3 -I -c "...assert both Passed..." ; echo "exit=$?"  -> exit=0
  last lines: "Passed Passed" / "exit=0"
CHECKS:
 pass - PlayMode tests and the 4 screenshot tests pass (18 passed / 4 skipped; screenshots 4/4, 24 PNGs).
 pass - mainmenu and map PNGs at 1080x1920 and 1080x2400, en and fa, were opened and viewed (see description below).
 pass - only the three MAY MODIFY files changed (git status shows MainMenuScreen.cs, MapScreen.cs, UiRoot.cs; font asset restored).
WHAT I SAW:
 - Main menu en/fa: faint grid and scanlines on a navy gradient; large cyan TRACEBACK / Persian title with a soft cyan glow behind it and a thin cyan rule below; story in TextDim inside a cyan-edged panel; New Run is a solid cyan button with a soft glow and dark text; Continue is a PanelAlt button (disabled here, dim text) with "No saved run." visible under it; the selected language button has a cyan edge and cyan text, the other a dark edge and dim text. In Persian everything mirrors correctly (RTL story text, Persian labels); the selected edge moved to the Persian button.
 - Map en/fa: grid behind everything; header with the Integrity icon beside "Integrity 30/30" (icon moves to the right of the text in fa). Relay Gate (entry, Trace icon) has a cyan edge, glow and the cyan Breach button. Mainframe, Glass Archive and Signal Vault are dim (Disabled edge, TextDim text, Lock icon, "Locked"). Connectors are dim (no completed-to-available link in the screenshots). In fa the node icons, labels and status are right-aligned and the icon sits at the right edge. Text is readable and nothing overlaps or clips at either size.
 - Not visible in the screenshots (motion is off there, completed nodes do not occur): the glow pulse, the slide-ins, the completed-node check mark and the lit connectors. They are covered by code review only.
FLAGS:
 F1 | Decision: icon for the entry node | Chose: Trace (Lock is reserved for locked nodes so they read differently) | Other options: Lock | If wrong: change IconFor in MapScreen.cs
 F2 | Decision: check-mark for completed nodes | Chose: two rotated bars drawn in code, next to the "Completed" text, because the font may lack a check glyph | Other options: a text glyph | If wrong: replace BuildCheck in MapScreen.cs
 F3 | Decision: title bold styling | Chose: none; setting FontStyles.Bold made TMP log an Ellipsis-glyph warning that failed 6 PlayMode tests | Other options: bold with a font that has the glyph | If wrong: needs a font change outside this task
 F4 | Decision: the "pill-like" language buttons | Chose: kept the shared rounded sprite (no new pill sprite, Neon.cs is read only) | Other options: add a pill sprite | If wrong: add the sprite in Neon.cs
 F5 | Decision: UiRoot background | Chose: a solid Navy layer under Neon.Backdrop (the gradient sprite is partly transparent); the old Background object keeps its name | Other options: remove it | If wrong: edit UiRoot.cs
 F6 | Decision: map row heights | Chose: RowHeight 430 and tighter spacing so the new icon rows do not squeeze labels to zero height | Other options: smaller labels | If wrong: edit constants in MapScreen.cs
 F7 | Decision: slide-ins start 0.04 s late and the title glow is a faint wide rectangle (alpha 0.18) | Chose: delay so the layout is settled when Motion.SlideIn reads the home position (a forced layout rebuild triggered the TMP warning); glow looks a little boxy behind the title | Other options: ForceRebuild, lower alpha | If wrong: lower the glow alpha in MainMenuScreen.cs
 F8 | Decision: replaying the entrance when the screen is shown again | Chose: a small internal ShowHook component (defined in MainMenuScreen.cs, also used by MapScreen) that flags OnEnable | Other options: a new interface member (not allowed) | If wrong: remove it, motion then plays only once
 F9 | Decision: Unity run budget | Chose: used 6 runs (3 failed PlayMode runs from the bold and layout warning, 1 baseline run with changes stashed to prove the baseline passes, 1 passing PlayMode run, 1 screenshot run) | If wrong: n/a
QUESTIONS: none
SUSPECT: none
FILES:
 Assets/Traceback/Presentation/UI/Screens/MainMenuScreen.cs (modified)
 Assets/Traceback/Presentation/UI/Screens/MapScreen.cs (modified)
 Assets/Traceback/Presentation/UI/UiRoot.cs (modified)
 _orchestrator/outputs/S10.T18/return.md (new)
 Screenshots in Logs/screenshots (regenerated, not tracked).
