TASK: S10.T20
STATUS: DONE
SUMMARY: The reward screen, the Victory/Defeat screen and the confirm, error, toast and fatal overlays are restyled in the neon cyber look with their motion (card slide-ins with 0.06 s stagger, title pop, toast fade). PlayMode (18 passed, 4 skipped, including the New Run confirmation test) and all 4 screenshot tests pass. This task was resumed after an interruption from the files on disk; Reward and Result were already done, Overlays.cs was finished in the second part.
VALIDATION: cd /home/developer/projects/games && python3 -I -c "...assert both Passed..." ; echo "exit=$?"  -> exit=0
  last lines: "Passed Passed" / "exit=0"
CHECKS:
 pass - PlayMode tests (incl. New Run confirmation) and the 4 screenshot tests pass.
 pass - reward and victory PNGs at 1080x1920 and 1080x2400, en and fa, viewed (below).
 pass - only RewardScreen.cs, ResultScreen.cs, Overlays.cs changed by this task (font asset restored).
WHAT I SAW:
 - Reward en/fa: the heading sits in a faint cyan glow; the three cards (CardView styling from T19) are in a row with cyan cost badges, readable text, and in fa they mirror (badge on the left, text right aligned, card order right to left). Take is greyed (nothing selected, dim text, no glow); Skip is a dark button with a cyan edge. Grid visible behind.
 - Victory en/fa: a large cyan title inside a cyan-edged banner panel with a strong glow ("ARCHIVE SECURED" wraps to two lines in en at 110 pt, fits in fa), the reason panel with an Integrity icon at its start edge (left in en, right in fa) and the story text beside it, Seed line in TextDim, Restart solid cyan with glow, Main Menu dark with a cyan edge.
 - Not visible (motion off, and no Defeat or overlay screenshots exist): pop, slides, toast fade, selected-card glow on reward, Defeat magenta look, dialogs, toast, fatal. Covered by code review and the PlayMode tests only.
FLAGS:
 F1 | Decision: icons in the result panel | Chose: Integrity for Victory and for integrity defeat, Lock for Lockdown | Other options: Trace for Lockdown | If wrong: edit ResultScreen.Refresh
 F2 | Decision: Defeat colour | Chose: Magenta (title, banner edge, glow, reason edge) | Other options: Danger | If wrong: change tone in ResultScreen.Refresh
 F3 | Decision: reuse of ShowHook | Chose: reuse the internal ShowHook defined in MainMenuScreen.cs (T18) for replaying entrance motion | Other options: local copy | If wrong: copy it
 F4 | Decision: toast hide | Chose: Motion.Value on the same "fade" channel as Motion.Fade, deactivating at alpha 0; with motion off it hides at once; the toast CanvasGroup never blocks raycasts | Other options: none | If wrong: edit ToastOverlay.Hide
 F5 | Decision: fatal screen | Chose: Navy 0.95 backdrop with a centred Danger-edged panel and glow; message text colour changed from Danger to Text for contrast | Other options: keep Danger text | If wrong: edit FatalOverlay
 F6 | Decision: reward heading glow | Chose: a faint wide rectangular glow (alpha 0.18), a little boxy | Other options: lower alpha | If wrong: edit RewardScreen.Build
 F7 | Decision: Take button when nothing is selected | Chose: TextDim label and no glow | Other options: dark text | If wrong: edit ShowSelection
QUESTIONS: none
SUSPECT: none
FILES:
 Assets/Traceback/Presentation/UI/Screens/RewardScreen.cs (modified)
 Assets/Traceback/Presentation/UI/Screens/ResultScreen.cs (modified)
 Assets/Traceback/Presentation/UI/Overlays.cs (modified)
 _orchestrator/outputs/S10.T20/return.md (new)
