TASK: S4.T8
STATUS: DONE
SUMMARY: Wrote AppScreen, ContinueStatus, IUiHost, Localizer and GameApp in Assets/Traceback/Presentation/App/ per the interfaces; Submit runs execute, commit, adopt, notify with Busy gating (try/finally so Busy never sticks). Continue only adopts a loaded, non-terminal save; ui.fatal.content already existed from S4.T9.
VALIDATION: cd /home/developer/projects/games && python3 -I _orchestrator/checks/ui_check.py . ; echo "exit=$?" -> exit=0
  RESULT: PASS
CHECKS:
- INTERFACES exact: pass - all listed members present (extra private helpers only).
- Submit order and Busy gating: pass - rejected command toasts error.<snake>, failed commit shows retryable error, State untouched in both.
- Continue never adopts terminal/invalid save: pass - StatusOf maps Victory/Defeat to ui.continue.finished and load errors to their keys.
- ui_check.py passes: pass.
- NOT compiled (no Unity here): code re-read only.
FLAGS:
F1 | Decision: inside GameApp the property Screen hides UnityEngine.Screen | Chose: UnityEngine.Screen.orientation fully qualified | Other options: alias | If wrong: one line
F2 | Decision: public methods also return early when not ready (content failed to load) | Chose: guard with _ready | Other options: none | If wrong: remove guards
F3 | Decision: if the catalog itself fails to load, the fatal message is the raw first message (no Loc) | Chose: raw text | Other options: hard-coded string (forbidden) | If wrong: n/a
F4 | Decision: StartNewRun does not raise Committed (it is not a command) | Chose: no event | Other options: raise with empty events | If wrong: add one call
F5 | Decision: seed mixing = ticks*LCG const XOR tickcount*const XOR ticks>>17 | Chose: this | Other options: any fixed mix | If wrong: ChooseSeed
F6 | Decision: Restart/GoToMainMenu/SetLanguage not Busy-gated except RequestNewRun/ContinueRun/StartNewRun (Busy is only true inside a synchronous call) | Chose: as written | Other options: gate all | If wrong: add checks
QUESTIONS: none
SUSPECT: none
FILES: Assets/Traceback/Presentation/App/{AppScreen,ContinueStatus,IUiHost,Localizer,GameApp}.cs; this return.md.
