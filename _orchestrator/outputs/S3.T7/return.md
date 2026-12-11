TASK: S3.T7
STATUS: DONE
SUMMARY: Added SimulationTests.cs, a scripted-policy driver (Careful and Reckless) that plays full runs through RunEngine, with 5 NUnit tests covering Victory on both branches, Reckless Lockdown, and determinism. All 5 pass, and the full CoreTests suite (97 tests) passes.
VALIDATION: cd /home/developer/projects/games && set -o pipefail && ~/.dotnet/dotnet test tools/CoreTests/CoreTests.csproj 2>&1 | tail -3 ; echo "exit=$?" -> exit=0; last 2 lines: "" and "Passed!  - Failed:     0, Passed:    97, Skipped:     0, Total:    97, Duration: 178 ms - CoreTests.dll (net10.0)"
CHECKS:
  - Victory test passes for node.glass_archive - pass (seed 4 found; 35 commands, 11 player turns; exactly 2 Reward visits; relay_gate and glass_archive completed; final events contain RunWon)
  - Victory test passes for node.signal_vault - pass (seed 4 found; 37 commands, 12 player turns; exactly 2 Reward visits; relay_gate and signal_vault completed; final events contain RunWon)
  - Reckless Lockdown test passes - pass (seed 1 found on node.glass_archive; 28 commands, 8 player turns; DefeatReason Lockdown; final events contain Lockdown)
  - Determinism re-run matches for both branches - pass (same command list and same final RngState on re-run of the found seed)
  - simulation-log.txt contains the seeds and one full command list - pass (seeds, counts and the full 35-line glass_archive command list)
  - every Execute returns Ok, runs capped at 400 commands - pass (Execute failure asserts; cap ends a run as Capped, and the tests require Capped == false)
FLAGS:
  F1 | Decision: Reward choice for the Reckless policy | Chose: always ChooseReward 0 | Other options: reuse the Careful reward rule | If wrong: Reckless runs take different rewards, which changes its seeds and lines; the Lockdown seed would change.
  F2 | Decision: branch used for the Reckless Lockdown test | Chose: node.glass_archive | Other options: node.signal_vault | If wrong: change the branch constant in RecklessPolicy_LosesToLockdown_OnGlassArchive; seed may change.
  F3 | Decision: Careful reward rule for Overclock (card.overclock, bandwidth only) | Chose: skip it, take the next offer with a damage or shield effect; SkipReward if none | Other options: take index 0 regardless | If wrong: the reward rule in ChooseCarefulReward changes and the Careful runs change.
  F4 | Decision: Careful card qualification | Chose: a card qualifies only if it deals damage or gains shield while the Attack intent exceeds the player's shield; Cold Cache and Overclock are never played | Other options: play any playable card | If wrong: ends the "End turn when no card qualifies" rule; PickCareful changes.
  F5 | Decision: lethal check | Chose: damage after enemy shield is compared with enemy integrity | Other options: compare raw amount | If wrong: only the lethal priority changes.
  F6 | Decision: determinism test covers both branches | Chose: one test per branch | Other options: only glass_archive | If wrong: remove the signal_vault case; no other effect.
  F7 | Decision: PlayerTurns counts TurnStarted events | Chose: count of TurnStarted events across the run | Other options: count EndTurn commands | If wrong: the player turn number in the log changes by the number of combats.
  F8 | Decision: "Best result" for Assert.Fail | Chose: most completed nodes, then most player turns | Other options: phase only | If wrong: only the failure message changes.
QUESTIONS: none
SUSPECT: none
FILES:
  - /home/developer/projects/games/Assets/Traceback/Tests/EditMode/SimulationTests.cs (new)
  - /home/developer/projects/games/_orchestrator/outputs/S3.T7/simulation-log.txt (new)
  - /home/developer/projects/games/_orchestrator/outputs/S3.T7/return.md (new)
  - Removed (cleanup): /home/developer/projects/games/tools/CoreTests/bin, /home/developer/projects/games/tools/CoreTests/obj, /home/developer/projects/games/tools/CoreTests/TestResults (if present)
