TASK: S4.T10
STATUS: DONE
SUMMARY: Wrote the combat screen, tutorial overlay, pure combat log builder and the installer that registers ScreenRegistry.CombatFactory, all under Assets/Traceback/Presentation/UI/Combat/. Nothing could be compiled (no Unity here); files were re-read against the real Core and Presentation signatures and ui_check.py passes.
VALIDATION: cd /home/developer/projects/games && python3 -I _orchestrator/checks/ui_check.py . ; echo "exit=$?"  -> exit=0
  RESULT: PASS
  exit=0
CHECKS:
 INTERFACES exact, factory registered: pass - CombatScreen : IScreenView (sealed), TutorialOverlay (sealed plain class), CombatLog.Lines with the given signature, CombatScreenInstaller with BeforeSceneLoad Install() setting CombatFactory.
 Select-then-Play, unaffordable reason, lockdown warning, intent kind and amount, piles, Bandwidth cap, Trace levels: pass - Trace cyan below 70, amber plus ui.combat.trace_warning from 70, red from 90 (integer math against rules.TraceMax); Play enabled iff RunEngine.Preview is Playable (lockdown stays playable); selection and preview never call Submit.
 Tutorial 3 pages, skippable, persists: pass - pages Bandwidth, Trace, Intent with cyan outline on stats Bandwidth, Trace box, Intent row; Skip (every page) and Got it (last page) submit MarkTutorialSeen(revision) and hide; shown only while TutorialSeen is false.
 ui_check.py passes: pass - exit=0.
FLAGS:
 F1 | Decision: layout cannot be compiled or viewed here | Chose: fixed heights tuned for 1080x1920 (bottom band content about 800 of 806 px) | Other options: scale cards, shrink hand | If wrong: bottom band may overflow slightly at 1920 tall; adjust sizes in CombatScreen.BuildBottom.
 F2 | Decision: Skip button on last page | Chose: Skip stays visible on all pages; last page shows Skip + Got it (Next hidden) | Other options: hide Skip on last page | If wrong: remove Skip on last page in TutorialOverlay.Refresh.
 F3 | Decision: tutorial dim scrim color | Chose: Color(0,0,0,0.55) literal, because Theme has no scrim color | Other options: Theme.Background with alpha | If wrong: swap in TutorialOverlay constructor.
 F4 | Decision: preview when card is unaffordable and would also lock down | Chose: show only the unaffordable reason (card cannot be played) | Other options: show both | If wrong: extend status text in CombatScreen.RefreshSelection.
 F5 | Decision: page indicator | Chose: three colored dots (no text, no new key) | Other options: "1/3" text needs a new key | If wrong: add a catalog key.
 F6 | Decision: log clearing beyond the CombatStarted event | Chose: also clear when NodeId changes or Turn decreases (covers renders with no events) | Other options: only on CombatStarted | If wrong: remove the check in CombatScreen.TrackLog.
 F7 | Decision: Persian layout | Chose: two-child rows swap sibling order, bars fill from the right, hand scroll content stays left-anchored (Ui.HorizontalScroll) | Other options: custom RTL scroll | If wrong: hand starts at the left edge in Persian.
 F8 | Decision: enemy name for DamageDealt/ShieldGained/IntentExecuted | Chose: enemy id from the latest CombatStarted event, else state.Combat.EnemyId | Other options: none (event subject is "enemy") | If wrong: n/a.
 F9 | Decision: Trace value shown as percent | Chose: combat.Trace shown directly as percent (catalog and TraceMax=percent semantics) | Other options: scale by TraceMax | If wrong: change in CombatScreen.Refresh.
 No catalog key was missing; no UI kit method needed a workaround.
QUESTIONS: none
SUSPECT: none
FILES:
 Assets/Traceback/Presentation/UI/Combat/CombatScreen.cs
 Assets/Traceback/Presentation/UI/Combat/TutorialOverlay.cs
 Assets/Traceback/Presentation/UI/Combat/CombatLog.cs
 Assets/Traceback/Presentation/UI/Combat/CombatScreenInstaller.cs
 _orchestrator/outputs/S4.T10/return.md
