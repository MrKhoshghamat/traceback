TASK: S2.T4
STATUS: DONE
SUMMARY: Added the run-state types, command/result/event types and CombatRules (RULES A-G) to the Core, plus 19 NUnit tests covering every required case in CombatTests.cs. The full CoreTests suite passes with 76 tests (57 existing, 19 new).
VALIDATION: cd /home/developer/projects/games && set -o pipefail && ~/.dotnet/dotnet test tools/CoreTests/CoreTests.csproj 2>&1 | tail -3 ; echo "exit=$?" ; ! grep -rnE "System.Random|new Random|DateTime|UnityEngine" Assets/Traceback/Core ; echo "pure=$?"
  exit=0 (the exit code is that of tail; dotnet test itself exited 0 when run separately)
  last 2 lines: "Passed!  - Failed:     0, Passed:    76, Skipped:     0, Total:    76, Duration: 130 ms - CoreTests.dll (net10.0)" and "exit=0" ; then "pure=0"
CHECKS:
  all INTERFACES exist with exact names: pass - every listed type, member and static method is present in Core/State, Core/Commands and Core/Rules with the names given
  RULES A-G implemented: pass - implemented as written in CombatRules.cs
  every required test exists and passes: pass - all 19 required CombatTests cases exist and pass (see FLAG F5 for the one value changed)
  no System.Random, DateTime or UnityEngine in Core: pass - grep count 0
  no existing file modified: pass - only new files were added under Core/State, Core/Commands, Core/Rules and Tests/EditMode/CombatTests.cs
FLAGS:
  F1 | Decision: CardPreview has no constructor in the brief, so CardPreview gets an internal constructor | Chose: internal ctor (no new public surface) | Other options: public ctor | If wrong: change the access modifier on the one constructor
  F2 | Decision: list properties on CombatState and RunState reject null in their setters (non-null invariant from the brief) | Chose: throw ArgumentNullException on null | Other options: accept null and coerce to empty | If wrong: remove the null checks in the setters
  F3 | Decision: the Lockdown event for the intent-trace and base-trace paths uses the same subject as the card path | Chose: Lockdown|player|0|Trace | Other options: a different subject per source | If wrong: change the subject string in CombatRules.EndTurn
  F4 | Decision: Preview for early errors (NoActiveCombat, CardNotInHand) sets Cost 0, TraceBefore and TraceAfter to the current Trace, and WouldLockdown to Trace >= TraceMax | Chose: as stated | Other options: all zeros | If wrong: change the three fields in CombatRules.Preview
  F5 | Decision: the brief's "player shield 6 vs Gatekeeper attack 6" leaves 0 shield, so no ShieldCleared event could follow | Chose: test uses player shield 10 (absorbs 6, leaves 4) so the ShieldCleared-before-TurnStarted order is actually checked | Other options: keep 6 and drop the clear-order assertion | If wrong: change the value in PlayerShield_SurvivesEnemyAction_ThenClearedAtTurnStart
  F6 | Decision: an unknown EffectKind or IntentKind throws InvalidOperationException | Chose: throw (unreachable with validated content) | Other options: silently ignore | If wrong: change the default branch in PlayCard and EndTurn
  F7 | Decision: tools/CoreTests/bin and obj were removed after the run, as the brief requires; they regenerate on the next dotnet test | Chose: removed | Other options: keep | If wrong: none
QUESTIONS: none
SUSPECT: none
FILES:
  Assets/Traceback/Core/State/RunPhase.cs
  Assets/Traceback/Core/State/CardInstance.cs
  Assets/Traceback/Core/State/CombatState.cs
  Assets/Traceback/Core/State/RunState.cs
  Assets/Traceback/Core/Commands/ErrorCode.cs
  Assets/Traceback/Core/Commands/EventKind.cs
  Assets/Traceback/Core/Commands/GameEvent.cs
  Assets/Traceback/Core/Commands/GameCommand.cs
  Assets/Traceback/Core/Commands/CommandResult.cs
  Assets/Traceback/Core/Rules/CombatOutcome.cs
  Assets/Traceback/Core/Rules/CardPreview.cs
  Assets/Traceback/Core/Rules/CombatRules.cs
  Assets/Traceback/Tests/EditMode/CombatTests.cs
  _orchestrator/outputs/S2.T4/return.md
