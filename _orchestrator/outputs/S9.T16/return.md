TASK: S9.T16
STATUS: DONE
SUMMARY: Added the neon palette to Theme, the procedural Neon kit (sprites, grid texture, six icons, Panel, AddGlow, Backdrop) and made Ui.Panel and Ui.Button use sliced rounded sprites. NeonTests (6 tests) and the 5 smoke tests pass in one Unity run, and Edit Mode is 141/141.
VALIDATION: python3 -I -c "...playmode-results.xml..." ; echo "exit=$?" -> exit=0; last line: "Passed 11" then "exit=0". Edit Mode: Passed 141 141.
CHECKS:
 NeonTests, smoke tests and Edit Mode 141/141: pass - 11 passed, 4 screenshot tests skipped, 1 Unity PlayMode run.
 Existing Theme fields and Ui signatures unchanged: pass - only values changed in Theme, only sprite/type lines added in Ui.
 No file outside OUTPUT and MAY MODIFY changed: pass - only Theme.cs, Ui.cs, Neon.cs, NeonTests.cs and their .meta files; TracebackFont.asset restored with git checkout.
FLAGS:
 F1 | Decision: Backdrop gradient must tint from PanelAlt (top) to Navy (bottom), but Image.color is a single color | Chose: a private VerticalTint mesh effect (in Neon.cs) colors top and bottom vertices | Other options: solid Navy image under a PanelAlt-tinted gradient | If wrong: replace the effect with a child image
 F2 | Decision: AddGlow keeps the glow around a layout-driven target | Chose: private GlowFollower component syncs anchors/offsets in LateUpdate (one frame lag), glow color used as given including its alpha | Other options: static one-time placement | If wrong: remove the component
 F3 | Decision: Backdrop Grid uvRect updates through a private GridTiler component on rect changes | Chose: component | Other options: set once on creation | If wrong: remove component
 F4 | Decision: scanline rows share row 0 with the bottom grid line, which stays alpha 1 | Chose: max of the two | Other options: none | If wrong: adjust texture
QUESTIONS: none
SUSPECT: none
FILES: Assets/Traceback/Presentation/UI/Neon.cs (+.meta), Assets/Traceback/Tests/PlayMode/NeonTests.cs (+.meta), Assets/Traceback/Presentation/UI/Theme.cs, Assets/Traceback/Presentation/UI/Ui.cs, _orchestrator/outputs/S9.T16/return.md
