# Handover - Traceback
Storage: Folder /home/developer/projects/games/_orchestrator
Code: GitHub MrKhoshghamat/traceback@master (public); PC /home/developer/projects/games
Prompt version: Orchestrator v6.14 - Last updated: 2026-12-12 - Mode: Auto - Path: Full

## In one minute
Last time: Neon cyber restyle delivered (sprints 9-10 accepted, orchestrator polish D33). Released v0.2.0-dev (commit c3d06cb), checksum verified.
Now:       Delivered; waiting for the user's device check of v0.2.0-dev.
Next:      Record the device result. Open: Persian text review by a native speaker, more devices, store release (signing key + AAB).

## Goal
Traceback: a Unity 6 LTS portrait Android roguelike deckbuilder. It has a plain C# core, saves and tests, and runs Main Menu → Victory/Defeat. It targets Persian users and supports English and Persian UI. Chat is in English.

## Where we are
Stop: delivery (UI restyle)
Current sprint: none

## Decisions that shape the remaining work
D29 restyle plan; F24-F28 style defaults (accepted); D30 4-file tasks. Kit APIs: Neon (Rounded, RoundedEdge, Glow, VerticalGradient, GridTexture, Icon(NeonIcon), Panel, AddGlow, Backdrop) and Motion (Enabled, Fade, SlideIn, Value, Pop, FloatText). Screenshot test disables Motion. Unity runs: tools/run-editmode-tests.sh, run-playmode-tests.sh, capture-screenshots.sh (xvfb); APK: xvfb-run -a tools/build-android-dev.sh. Discard play-time changes to TracebackFont.asset before commits.

## Waiting on the user
device check of v0.2.0-dev

## Tasks
Counts: 22 accepted / 0 running / 0 blocked / 0 paused / 0 pending

## Metrics so far
Launches: 14 - sub-agent tokens about 1.4 M - First-try pass: S7-S9 all first try

## Files
ledger.md, decisions.md, roadmap.md, task-board.md, handover.md, traceability.md, launches/ (briefs), outputs/ (returns), checks/ui_check.py

## How to resume
Start a new session with the Orchestrator skill.
Attach this file (and the state files, if you have them), then say: "Resume from the handover."
