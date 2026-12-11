TASK: S2.T5
STATUS: DONE
SUMMARY: Added RunEngine (StartRun, Execute with validation in the brief's order, node availability, preview, reward and victory/defeat handling) and NodeStatus, built on the S2.T4 types without changing them. Added 16 NUnit tests in RunTests.cs; the full CoreTests suite passes with 92 tests.
VALIDATION: cd /home/developer/projects/games && set -o pipefail && ~/.dotnet/dotnet test tools/CoreTests/CoreTests.csproj 2>&1 | tail -3 ; echo "exit=$?" ; ! grep -rnE "System.Random|new Random|DateTime|UnityEngine" Assets/Traceback/Core ; echo "pure=$?"
  exit=0 (tail's exit code; the dotnet test run on its own also exited 0)
  last 2 lines: "Passed!  - Failed:     0, Passed:    92, Skipped:     0, Total:    92, Duration: 154 ms - CoreTests.dll (net10.0)" and "exit=0" ; then "pure=0"
CHECKS:
  INTERFACES exact (RunEngine, NodeStatus, GetNodeStatus, AvailableNodes, Preview signatures): pass - as specified; no S2.T4 interface changed
  RULES A-L implemented: pass - StartRun (A), validation order (B), clone and revision (C), availability (D), SelectNode (E), PlayCard and EndTurn with outcome handling (F, G, H), ChooseReward (I), SkipReward (J), HEAL (K), MarkTutorialSeen (L)
  every required test exists and passes, including the earlier suites: pass - all 16 required RunTests cases exist and pass; 76 earlier tests still pass
  rejected commands return the same reference with no events: pass - AssertRejected checks AreSame, RngState, Revision and zero events for each rejection
  no System.Random, DateTime or UnityEngine in Core: pass - grep count 0
FLAGS:
  F1 | Decision: the brief says selecting glass_archive makes signal_vault Locked, but rule D derives status from CompletedNodeIds, so signal_vault is only locked once glass_archive is completed | Chose: rule D as written; the branch test completes glass_archive before checking | Other options: change rule D to lock on selection | If wrong: change GetNodeStatus/AvailableNodes and the two branch tests
  F2 | Decision: RunEngine.Preview returns a zeroed CardPreview with NoActiveCombat whenever Phase is not Combat, even if Combat is still set (Defeat keeps it) | Chose: as stated in the brief ("NoActiveCombat when not in Combat") | Other options: delegate to CombatRules.Preview when Combat is non-null | If wrong: change the first condition in RunEngine.Preview
  F3 | Decision: GetNodeStatus returns Locked for an unknown node id; AvailableNodes returns an empty list if the last completed id is not in db.Nodes | Chose: defensive fallback | Other options: throw | If wrong: change the two fallbacks
  F4 | Decision: Execute throws ArgumentNullException for a null command and ArgumentException for an unknown command type, because no ErrorCode exists for them | Chose: throw | Other options: a new error code (would change the ErrorCode interface) | If wrong: map them to a new ErrorCode in a later task
  F5 | Decision: the reward pool copy takes Math.Min(RewardChoiceCount, pool size) ids | Chose: min, so a small pool cannot throw | Other options: require pool size >= count | If wrong: none expected, the content pool has 6 entries
  F6 | Decision: the boss-kill path and the reward path both append CurrentNodeId to CompletedNodeIds before the phase change, and clear Combat | Chose: as written in H | If wrong: none
  F7 | Decision: tests reach fight outcomes by setting enemy integrity to 1 and moving a Signal Spike into hand (a helper in RunTests.cs), and set Trace or PlayerIntegrity directly where the brief allows | Chose: as the brief permits | Other options: play through with random draws | If wrong: none, tests only
  F8 | Decision: the CardPreview internal constructor from S2.T4 (F1 there) is reused here, so no public surface was added | Chose: as is | If wrong: see S2.T4 F1
QUESTIONS: none
SUSPECT: none
FILES:
  Assets/Traceback/Core/Rules/RunEngine.cs
  Assets/Traceback/Core/Rules/NodeStatus.cs
  Assets/Traceback/Tests/EditMode/RunTests.cs
  _orchestrator/outputs/S2.T5/return.md
