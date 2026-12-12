TASK: S9.T17
STATUS: DONE
SUMMARY: Added the Motion helper (Fade, SlideIn, Value, Pop, FloatText, easing, hidden runner) and made UiRoot.ShowScreen fade each screen in over 0.2 s; the screenshot test disables Motion in setup and restores it in teardown. PlayMode is 18 passed (5 smoke, 6 Neon, 7 Motion, 4 screenshot tests skipped), the 4 screenshot tests pass with 24 PNGs, and Edit Mode is 141/141.
VALIDATION: python3 -I -c "...screenshots-results.xml..." && test "$(ls Logs/screenshots/*.png | wc -l)" -ge 24 ; echo "exit=$?" -> exit=0; last lines: "Passed 4" then "exit=0".
CHECKS:
 MotionTests and smoke tests pass; 4 screenshot tests pass with 24 PNGs; Edit Mode 141/141: pass - one PlayMode run (18 passed), one screenshot run (24 PNGs), one Edit Mode run.
 Fade never changes interactable or blocksRaycasts: pass - Fade writes only CanvasGroup.alpha; test 6 asserts both stay true while alpha < 1.
 No file outside OUTPUT and MAY MODIFY changed: pass - Motion.cs, MotionTests.cs, UiRoot.cs, LayoutScreenshots.cs plus .meta; TracebackFont.asset restored with git checkout.
FLAGS:
 F1 | Decision: tweens apply their start value at once for Fade, Value, Pop and FloatText (not SlideIn, which captures its home position on its first runner frame as specified) | Chose: apply at start | Other options: wait for the first Update | If wrong: change Start applyNow
 F2 | Decision: FloatText label is 800 wide, centered anchors, height from Ui.MinLineHeightFactor | Chose: that | Other options: other sizes | If wrong: edit FloatText
 F3 | Decision: Pop uses EaseOutBack on both halves (1 to scale, scale to 1) | Chose: that | Other options: one bump curve | If wrong: edit Pop
 F4 | Decision: Motion calls outside Play Mode apply end states at once (no runner created) | Chose: guard with Application.isPlaying | Other options: none | If wrong: remove guard
 F5 | Decision: extra tests beyond the six listed (FloatText self-destroys) | Chose: added, 7 Motion tests in total | Other options: none | If wrong: delete test
QUESTIONS: none
SUSPECT: none
FILES: Assets/Traceback/Presentation/UI/Motion.cs (+.meta), Assets/Traceback/Tests/PlayMode/MotionTests.cs (+.meta), Assets/Traceback/Presentation/UI/UiRoot.cs, Assets/Traceback/Tests/PlayMode/LayoutScreenshots.cs, _orchestrator/outputs/S9.T17/return.md
