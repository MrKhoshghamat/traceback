# Handover - Traceback
Storage: Folder /home/developer/projects/games/_orchestrator
Code: GitHub MrKhoshghamat/traceback@master (public); PC /home/developer/projects/games
Prompt version: Orchestrator v6.14 - Last updated: 2026-12-12 - Mode: Auto - Path: Full

## In one minute
Last time: v0.1.0-dev APK published and verified on the user's phone. New goal (D29): neon cyber restyle with motion and art drawn in code. Sprint 9 (neon kit S9.T16, motion kit S9.T17) accepted; tests 141 / 18 / 4 re-run by the orchestrator.
Now:       Sprint 9 checkpoint sent; it asks for "go" on sprint 10.
Next:      Sprint 10: S10.T18 menu+map, S10.T19 combat+tutorial, S10.T20 reward+result+dialogs (Sonnet Medium, 1 launch). Then the orchestrator reruns all suites, reviews the 24 screenshots, refreshes docs/screenshots, rebuilds the APK (xvfb-run) and publishes a new pre-release.

## Goal
Traceback: a Unity 6 LTS portrait Android roguelike deckbuilder. It has a plain C# core, saves and tests, and runs Main Menu → Victory/Defeat. It targets Persian users and supports English and Persian UI. Chat is in English.

## Where we are
Stop: sprint 9 checkpoint
Current sprint: 10 (not started; briefs to be written after "go")

## Decisions that shape the remaining work
D29 restyle plan; F24-F28 style defaults (accepted); D30 4-file tasks. Kit APIs: Neon (Rounded, RoundedEdge, Glow, VerticalGradient, GridTexture, Icon(NeonIcon), Panel, AddGlow, Backdrop) and Motion (Enabled, Fade, SlideIn, Value, Pop, FloatText). Screenshot test disables Motion. Unity runs: tools/run-editmode-tests.sh, run-playmode-tests.sh, capture-screenshots.sh (xvfb); APK: xvfb-run -a tools/build-android-dev.sh. Discard play-time changes to TracebackFont.asset before commits.

## Waiting on the user
"go" for sprint 10, and confirmation of the S9 flags (recommended: accept all)

## Tasks
Counts: 19 accepted / 0 running / 0 blocked / 0 paused / 3 pending (S10)

## Metrics so far
Launches: 14 - sub-agent tokens about 1.4 M - First-try pass: S7-S9 all first try

## Files
ledger.md, decisions.md, roadmap.md, task-board.md, handover.md, traceability.md, launches/ (briefs), outputs/ (returns), checks/ui_check.py

## How to resume
Start a new session with the Orchestrator skill.
Attach this file (and the state files, if you have them), then say: "Resume from the handover."
