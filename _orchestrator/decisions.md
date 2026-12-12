# Decisions - Traceback

## Active
- D1 Storage is the folder `_orchestrator/` (user chose B). The skill's folder name is used instead of `.orchestrator/`.
- D2 Mode is Auto, Path is Full, scope is D (everything). The user approved git init.
- D3 Chat and final report are in English (user, 2026-12-11). This overrides the brief's Persian summary and the global Persian rule.
- D4 Levels are recorded as neutral tiers: Tier 1 to Tier 4 in increasing capability, plus Tier 5 for roadmap work only (R11 zero attribution).
- D5 Unity target is 6000.3.30f1 LTS (latest patch of the mature Unity 6.3 LTS line per the Unity release API on 2026-12-11; 6000.7.0f1 is two days old). Selected, not verified, because no Editor is installed. UI stack is uGUI + TextMeshPro (R1).
- D6 Content, text catalogs and saves are JSON. A small JSON reader/writer lives in the plain C# core, so the same code runs in Unity and in dotnet (I3), with no package dependency.
- D7 The UI is built in code from one bootstrap MonoBehaviour. The entry scene holds a single GameObject, and its YAML and .meta GUIDs are authored by hand with fixed GUIDs. An idempotent editor menu `Traceback/Setup Project` regenerates the scene, adds it to Build Settings and creates the font asset. This is the fallback if the hand-authored scene fails to import (R2).
- D8 Core tests are NUnit files in `Assets/Traceback/Tests/EditMode`. They're shared through linked compile with `tools/CoreTests/CoreTests.csproj`, which runs `dotnet test` outside Unity. That folder is outside Assets, so Unity ignores it.
- D10 Presentation tasks stay at T3 because no Unity compiler can check them (V = 2 floor).
- D11 OUTPUT for code tasks is a list of new folders that the task creates. Every file in them is new, so the three-file limit is counted per folder. Return reports go to `_orchestrator/outputs/<task>/return.md`.
- D12 Unity 6 compatibility: Core code is C# 9 and netstandard2.1-safe. It uses no `record`, `init`, `required`, file-scoped namespaces, global usings or nullable annotations, so `abstract record GameCommand` in the roadmap becomes `abstract class GameCommand` with the same members. The harness sets LangVersion 9.0.
- D13 `PersianShaper` adds `PrepareForRtlText(string)`. It returns shaped text in logical order with left-to-right runs pre-reversed, for TMP `isRightToLeftText = true` (correct multi-line wrapping). `Shape()` stays the full visual-order variant. This is an addition only.
- D14 Unity generates .meta files on first import. Only the entry scene and bootstrap script get hand-authored metas with fixed GUIDs (S5.T11).
- D15 Tests use NUnit 3 API only (Unity Test Framework compatible). The harness pins NUnit 3.14.0.
- D9 The Core is pure functional at the command level: `Execute(state, cmd)` clones the state and returns a candidate. The app saves the candidate first and adopts it only if the commit succeeds (§7 "publish after commit").

## Flags (confirmed by user 2026-12-11: "go as recommended")
- F1 Default language is Persian. An EN/FA toggle sits on the Main Menu. The choice is stored in `settings.json`, separate from the run save.
- F2 Persian rendering uses our own shaper in Core: contextual letter forms through Arabic Presentation Forms-B, lam-alef ligatures, and right-to-left reordering that keeps runs of Latin letters and digits left-to-right. It is unit-tested.
- F3 The font is Vazirmatn (SIL OFL 1.1, covers both Latin and Persian), downloaded with its license file. This is approval gate G2.
- F4 Persian mode shows Persian digits (۰-۹) and the `٪` sign.
- F5 Persian translations of all names and strings are drafted by the project and marked for native-speaker review in the README.
- F6 Unity-side C# compiling isn't verified here. There's no compile-only check with unofficial reference assemblies.
- F7 RNG is SplitMix64 with its 64-bit state serialized as a decimal string. The unbiased bounded int uses rejection sampling.
- F8 Run seed comes from the system clock at New Run (it's recorded and shown on the result screen). `TRACEBACK_SEED` and the dev menu can pin it for reproduction.

## Approval gates
- G1 Roadmap approval: APPROVED 2026-12-11 (user's reply "go as recommended" to the G1/G2 question).
- G2 APPROVED 2026-12-11 (same reply). New dependencies: NUnit, NUnit3TestAdapter and Microsoft.NET.Test.Sdk from nuget.org (test-only, outside Assets), and the Vazirmatn font from github.com (rastikerdar/vazirmatn release v33.003) into `Assets/Traceback/Fonts/`.

## Log
- 2026-12-11 F1-F8 confirmed; G1, G2 approved; D10-D15 added at the Sprint 1 planning pass.
- 2026-12-11 D1-D9 recorded at intake; F1-F8 logged as visible ambiguities with defaults before any dispatch.
- D16 check_dispatch flags C# generic type syntax (for example IReadOnlyList<CardDef>) as placeholders. That's a known false positive, accepted after reading. The file-count limit is applied per new folder (D11).
- F9 (S1.T2) The content loader accepts only schemaVersion 1. F10 (S1.T2) The loader ignores unknown object keys. F11 (S1.T2) The JSON parser rejects duplicate keys and has a nesting limit of 256. To confirm at the Sprint 1 checkpoint.
- D17 Type B (brief defect): the S1.T3 brief put fixed numbers (3 Bandwidth, 5 base Trace, 100%) into the tutorial, Lockdown warning and defeat text. S4 replaces them with placeholders filled from RulesDef (MAY MODIFY traceback_text.json).
- F12-F16 (S1.T3) Persian glossary draft: Trace = ردیابی, Integrity = سلامت, Lockdown = لاک‌داون (loanword), Run = عملیات, BW cost = پهنا. The UI applies Digits.Localize, then PrepareForRtlText. To confirm at the checkpoint.
- 2026-12-11 Sprint 1 checkpoint: user confirmed F9-F16 (A for Q1-3). Q4 = B: run Sprint 2 and Sprint 3 back to back, stopping only for decisions or gates.
- D18 Type B (brief defect, roadmap rule D): the unchosen branch must lock as soon as a branch is entered, not when it is completed (brief §3 and the coverage table). Minor fix by the orchestrator: 3 lines in RunEngine.AvailableNodes plus one assertion in RunTests. All 92 tests pass.
- F17 (S2.T4/T5) Accepted defaults: internal CardPreview ctor; null list setters throw; Lockdown subject 'player'; Preview outside combat returns NoActiveCombat; Execute throws on a null or unknown command type.
- F18 (S3.T6) Accepted defaults: terminal saves may hold a partial combat; an unreadable target counts as Malformed; Serialize writes the current schema constant; Commit never throws. F19 (S3.T7) Simulation policies: Careful never plays Cold Cache or Overclock; Reckless always takes reward 0. Seeds found: victory at seed 4 on both branches; Lockdown at seed 1.
- D19 With the user's Q4 = B, Sprint 4 started without a separate checkpoint. The Sprint 4 plan follows roadmap M4 and has no approval gates.
- D20 REV-S3 (independent save review): 0 High, 0 Medium, 4 Low. F1 fixed by the orchestrator (minor fix: ReplaceByCopy checks that the temp file exists and restores the target from .bak if Move fails). F2-F4 (a misreported category for a null combat node, and missing fallback and ordering tests) were left as known Low items for delivery.
- F20 (S4.T8/T9) Accepted defaults: Ui.Recolor helper added; reward cards in one row; Persian text for new keys drafted (native review); dialogs close on a screen change; Restart, GoToMainMenu and SetLanguage are not Busy-gated (Busy is only true inside synchronous calls).
- F21 (S4.T10) Accepted defaults: fixed band heights tuned for 1080x1920 (9:20 gets extra space); Skip visible on every tutorial page; tutorial progress shown as dots; an unaffordable card shows only the Bandwidth reason; the Persian hand scroll starts at the left edge.
- 2026-12-11 Sprint 4 checkpoint: user replied go (Sprint 4 continuation accepted; F17-F21 accepted; Sprint 5 approved).
- F22 (S5.T11) Accepted defaults: the APK build turns off buildAppBundle if it was on; the build runs setup first if incomplete; the scene YAML format (SceneRoots, settings blocks) was written from Unity 6 format knowledge and is unverified.
- F23 (S5.T12) README states the save-review item as the code behaves (a null combat node or enemy is reported per the code path, not the brief's wording).
- D21 Delivery attribution sweep: the working files are clean. Name-check regexes and a temp path in planning files were redacted, and ui_check.py now decodes its pattern. Earlier commits c6780e8..90b3649 still contain those planning-file strings; rewriting history needs user approval (destructive).
- D22 2026-12-11 The user approved the history rewrite and the push. History was rewritten with redaction (pre-rewrite bundle kept in the session scratch folder), verified 0/9 commits with hits, and pushed to a new private repository MrKhoshghamat/traceback.
- D23 2026-12-11 Commit emails rewritten to the GitHub no-reply address (user approved) and force-pushed with a lease; the repository was made public at the user's request.
- D24 2026-12-11 S6.T13 closed REV-S3 F2-F4 (141 tests). Version is checked before other Malformed checks (documented order kept). The README's known limitations were corrected: it had stated F1 unfixed, but F1 was fixed in D20.
- D25 2026-12-11 Unity 6000.3.30f1 installed under ~/Unity and activated as Personal with the user's account (user-provided credentials, used once and not stored). First import: all four assemblies compile with 0 errors. Unity Edit Mode run: 141/141 passed. Orchestrator fix (over the 5-line minor-fix limit, logged): ProjectSetup imports the TMP Essential Resources and resumes after the import completes, because CreateFontAsset needs TMP Settings. The TMP essentials are committed. PackageManager.policy is git-ignored (license-derived, machine-specific).
- D26 2026-12-11 S7.T14 PlayMode smoke tests: 5/5 pass (independently re-run by the orchestrator). Orchestrator minor fix: a direct per-character TMP_FontAsset.HasCharacter check plus a guard that U+26A0 is reported missing (the log-based check alone might not catch warnings). README status updated: compile, setup idempotency, Edit Mode 141/141 and PlayMode 5/5 verified in Unity; the visual layout check, APK and device run remain.
- D27 2026-12-12 Visual review of the S8.T15 screenshots found combat labels drawing nothing (label height below the Vazirmatn line height, about 1.56 x point size) and English card costs cut off. The S8.T15 bounds checks had passed. Fix: Ui.Size keeps text labels at least 1.6 x font size, the preview row is 190, and card costs use NoWrap plus Overflow. LayoutScreenshots now fails when a label draws nothing or a cost is cut off; it was confirmed red before the fix and green after. The check is not in the smoke tests because the -nographics window is too small for real layouts. Android: added SDK cmake 3.22.1 (sha1 verified); the build needs a display (xvfb-run). APK built. vortex-engine/target was deleted with user approval.
- D28 2026-12-12 APK rebuilt after the label fix (fix confirmed in the IL2CPP metadata) and published as GitHub pre-release v0.1.0-dev. The user installed it on their Android phone and reported that everything worked. The device run is recorded as verified.
- D29 2026-12-12 New goal: a more attractive UI. The user chose neon cyber style, look plus motion, and art drawn in code. Plan: sprint 9 (neon kit, motion kit), sprint 10 (menu+map, combat+tutorial, reward+result+dialogs), then orchestrator verification, screenshots and APK. Approved with "go".
- F24 Color roles: cyan for the player (integrity, cards, safe Trace); magenta/red for danger (enemy, high Trace, Lockdown). Accepted (go).
- F25 Glow uses procedural sprites, not post-processing bloom. Accepted (go).
- F26 Grid and scanlines stay faint (alpha <= 0.06). Accepted (go).
- F27 Animations last 0.15-0.35 s and never block input, Busy or tests. Accepted (go).
- F28 Keep Vazirmatn; Vazirmatn-Bold is allowed for titles only if it is added to the font asset without breaking FontCoverage. Accepted (go).
- D30 S9.T16 changes 4 files (Neon.cs new, Theme.cs, Ui.cs, NeonTests.cs), and S9.T17 changes 4 files (Motion.cs new, UiRoot.cs, MotionTests.cs, LayoutScreenshots.cs). These are over the 3-file guideline; accepted as in D11, because each module ships with its tests.
- D31 2026-12-12 Sprint 9 accepted. Sub-agent flags (S9.T16 F1-F4: a vertex-tint gradient, a GlowFollower in LateUpdate, a GridTiler, scanlines merged with grid rows; S9.T17 F1-F5: start values applied at once, FloatText 800 wide, Pop EaseOutBack on both halves, no runner outside Play Mode, an extra test) are recommended for acceptance at the checkpoint.
- D32 2026-12-12 Sprint 9 flags accepted (go). Sprint 10 started: 1 launch, 3 tasks run in sequence by one agent (shared Unity project). Their MAY MODIFY files are backed up in .snapshots/s10-backup; git also holds them.
- D33 2026-12-12 Sprint 10 accepted. Visual review found boxy rectangular title glows (S10.T18 F7, S10.T20 F6) and oversized language buttons. Orchestrator fix (about 15 lines, over the minor-fix limit, logged as in D25): Neon.TextGlow (TMP Mobile SDF underlay halo) replaces the title AddGlow on the main menu and reward screens, and the language row is pinned at 120. The S10 flags are accepted as reviewed; bold text needs Overflow mode (TMP ellipsis-glyph warning).
- D34 2026-12-12 With the user's explicit instruction, pushed c3d06cb and published GitHub pre-release v0.2.0-dev (42 MB APK; TextGlow confirmed in the IL2CPP metadata; the downloaded checksum matches). An earlier combined commit-and-push had been blocked by the permission classifier; a scan of the pending files found no secrets.
