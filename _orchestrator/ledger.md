# Ledger - Traceback

## Original goal (verbatim summary pointer)
The original goal is the user's pasted "Traceback — Unity Implementation Brief" (sections 1-10), from 2026-12-11. The full text is in the session transcript. The parts that build depends on are listed below as R-IDs with their section numbers.
User additions, 2026-12-11: "make game for persian users and I want the game atleast two languages english and persian" · "in this environment only speak english to me" · chosen options: D (everything), Auto, B (folder storage), git init approved.

## Baseline (read-only recon, 2026-12-11)
- `/home/developer/projects/games` was empty. It was not a git repo (git init approved and done). It had no README, ProjectSettings or Packages.
- Unity Editor is not installed (no Hub, no editor paths, no `unity` binary). Android Build Support is unavailable. Licensing can't be checked.
- .NET SDK 10.0.404 and 11.0.100 are at `~/.dotnet`. python3 is present.
- Network reaches nuget.org and github.com. No NUnit packages are cached locally.

## Explicit requirements
- R1 §2.4 Empty repo → Unity 6 LTS, uGUI + TextMeshPro, exact version in README + ProjectVersion.txt, selected vs verified distinguished.
- R2 §2.5 Runnable entry scene in build settings; idempotent editor menu for generation if needed.
- R3 §3 Run flow: MainMenu → Map → Relay Gate → Reward → Map/branch → branch combat → Reward → Map → Mainframe boss → Result. States MainMenu, Map, Combat, Reward, Victory, Defeat. Branch lock.
- R4 §4 Combat rules (resources, turn setup, play card, end turn) exactly as specified.
- R5 §5 Content tables (10 cards, starter deck, reward pool, 4 enemies/nodes) in editable data with stable IDs.
- R6 §6 Plain C# core with no Unity dependency; commands return a stable error code or a state snapshot plus ordered events; text catalog; deterministic serializable RNG; Fisher–Yates; single command path with revision gating; folder layout `Assets/Traceback/{Core,Content,Presentation,Scenes,Editor,Tests}`.
- R7 §7 Versioned single save slot, atomic commit, validation on load, New Run confirmation, terminal runs can't Continue.
- R8 §8 Terminal aesthetic, combat layout, select-then-Play, Trace % preview with a Lockdown warning, Intent display, scrollable hand, safe area, 9:16 and 9:20, skippable tutorial, menu/result buttons.
- R9 §9 Edit Mode coverage table (8 areas); run tests where possible; smoke tests; APK if possible.
- R10 §10 README contents; final summary (in English per user 2026-12-11, overriding the brief's Persian).
- R11 §1 Zero attribution: no assistant, model or agent product names in any authored output, including these state files and commits.
- R12 (user) Target Persian users. At least English and Persian UI languages.

## Implied requirements
- I1 Persian needs right-to-left rendering with Arabic-script letter shaping, because uGUI/TMP doesn't shape Persian. It also needs a font with Persian glyphs. (reason: R12 + R1)
- I2 A language choice that persists outside the run save, so switching language never touches run state. (reason: R7 + R12)
- I3 Content and save JSON must parse in both Unity and plain .NET, so the core tests can run without Unity. (reason: R6 + no Unity here)

## Constraints
- No Unity Editor here: Unity-side code can't be compiled or run in this environment. Only the plain C# core can be built and tested (with dotnet).
- Offline single-player; out of scope: shops, accounts, multiplayer, ads, IAP, leaderboards, meta-progression, procedural maps.

## Deliverables
Unity project files, core, content, presentation, editor tooling, Edit Mode tests, a dotnet harness for the core tests, and the README.

## Acceptance criteria
The R9 coverage table passes under dotnet. Unity-side checks are listed as unexecuted, with maintainer steps.

## Tools check
| Tool | Needed for | Action needed |
|---|---|---|
| Unity 6 LTS Editor + Android module | Edit Mode run, scene smoke test, APK | Not installed. The maintainer runs these steps; reported as unexecuted. |
| NUnit NuGet packages | dotnet core tests | Download from nuget.org (approval gate G2) |
| Persian-capable font (Vazirmatn, SIL OFL 1.1) | Persian glyphs | Download from github.com (approval gate G2) |
Available: file read/write, shell, dotnet SDK, python3, git, sub-agent tool with model/effort selection, network.

## Open questions
See roadmap "Questions for approval".
