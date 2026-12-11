# Traceback

Traceback is an offline, single-player, portrait Android roguelike deckbuilder built in Unity, for Persian-speaking players, with English and Persian UI. A corporation is about to rewrite the city's public archive. Breach the core archive before Lockdown. All hacking in the game is fictional game state.

## Status

Built and run here:

- The plain C# core (`Assets/Traceback/Core`) and its tests were built and run with `dotnet test`. Core tests: 116 passed, 0 failed (.NET SDK 11.0.100, target net10.0), run on the machine where the core was built.
- Unity 6000.3.30f1 is recorded in `ProjectSettings/ProjectVersion.txt`. It is **not verified**: no Unity editor was available. No Unity-side code (scenes, UI, editor scripts, `GameApp`) has been compiled, opened, played or built into an APK.

Not executed (each item has a maintainer step):

- **Unity Edit Mode run.** Step: set `UNITY_PATH` and run `tools/run-editmode-tests.sh`, then check `Logs/editmode-results.xml`.
- **Editor play-through to Victory and to Lockdown.** Step: open `Assets/Traceback/Scenes/Traceback.unity`, press Play, and finish one run by winning and one by reaching Lockdown.
- **Continue from Map, Combat and Reward.** Step: stop Play in each phase, press Play again, and confirm Continue resumes the same phase.
- **9:16 (1080x1920) and 9:20 (1080x2400) layout and safe-area checks.** Step: add both Game view resolutions and check the layout in the Device Simulator.
- **Android APK build.** Step: run `tools/build-android-dev.sh` with `UNITY_PATH` set, or use the menu item (see Android build).
- **Device run.** Step: install `Builds/Android/Traceback-dev.apk` on an Android device and finish one run.

## Requirements

- Unity 6000.3.30f1 (Unity 6.3 LTS), with Android Build Support installed through Unity Hub (OpenJDK, Android SDK and NDK).
- .NET SDK 10 or later, for the tests that run outside the editor. NUnit 3.14.0 and related packages are restored from nuget.org on the first run.

## Open and run

1. In Unity Hub, add this repository folder and open it with Unity 6000.3.30f1.
2. On first import, `ProjectSetupAuto` runs `Traceback/Setup Project` if setup is incomplete. The setup creates the TMP font asset (from `Assets/Traceback/Fonts/Vazirmatn-Regular.ttf`), adds the scene to Build Settings, and sets the player settings (product and company name `Traceback`, portrait, application id `com.traceback.game`, IL2CPP, ARM64). It is safe to re-run from the menu.
3. Open `Assets/Traceback/Scenes/Traceback.unity` and press Play. The game starts in Persian; switch to English on the Main Menu.

Recommended checks: add the Game view resolutions 1080x1920 and 1080x2400 (portrait) to compare both ratios, and use the Device Simulator for safe areas.

## Tests

Core tests (no Unity needed):

```
dotnet test tools/CoreTests/CoreTests.csproj
```

The result is printed to the console; no results file is written. Last run: `Passed! - Failed: 0, Passed: 116, Skipped: 0, Total: 116`. Build output goes to `tools/CoreTests/bin` and `tools/CoreTests/obj`, which are git-ignored.

Unity Edit Mode (needs the Unity editor binary for 6000.3.30f1):

```
UNITY_PATH=/path/to/Unity tools/run-editmode-tests.sh
```

Results: `Logs/editmode-results.xml` and `Logs/editmode.log`. The script prints `exit code: <n>`.

Test files in `Assets/Traceback/Tests/EditMode` (the same files are compiled by the core test project and by the `Traceback.Tests.EditMode` assembly):

- `CombatTests.cs`: shields, draw and reshuffle, Trace and Lockdown, Bandwidth cap, card preview.
- `ContentTests.cs`: loads and validates the real content file; reports errors with field paths.
- `FontCoverageTests.cs`: every catalog character, after Persian preparation, has a glyph in Vazirmatn Regular.
- `HarnessSmokeTests.cs`: checks that the test harness runs.
- `JsonTests.cs`: the JSON parser's round trips and rejected inputs.
- `LocalizationTests.cs`: both languages load, have the same keys and placeholders, and fall back correctly.
- `PersianShaperTests.cs`: Persian letter joining, ZWNJ, right-to-left run order, digits.
- `RngTests.cs`: SplitMix64 golden values, shuffle, range checks.
- `RunTests.cs`: run start, card validation, branch choice, rewards, boss victory, Lockdown, determinism.
- `SaveTests.cs`: save codec, load errors, atomic commit and backup, file system adapter.
- `SimulationTests.cs`: scripted Careful runs reach Victory on both branches; a Reckless run loses to Lockdown.
- `TestPaths.cs`: finds the repository root for the tests (helper only, no tests).

## Android build

Unity menu: `Traceback/Build Android APK (Development)`. Command line:

```
UNITY_PATH=/path/to/Unity tools/build-android-dev.sh
```

Output: `Builds/Android/Traceback-dev.apk`. This is a development build (`BuildOptions.Development`) and an APK, not an app bundle. The build does not change signing settings. The script exits 2 if Android Build Support is missing, 1 if the build fails, and 0 on success. Log: `Logs/android-build.log`.

## Project layout

```
Assets/Traceback/
  Core/            Plain C# rules, content loading, JSON, RNG, save codec and store (no UnityEngine)
  Content/         Resources/traceback_content.json (rules, cards, enemies, nodes) and traceback_text.json (en, fa)
  Presentation/    GameApp (run state and the single command path), App helpers, UI screens and combat view
  Scenes/          Traceback.unity
  Editor/          Setup Project, automatic setup, Android build command, developer menu
  Tests/EditMode/  NUnit tests, shared by the core test project and the Unity Edit Mode assembly
  Fonts/           Vazirmatn Regular and Bold (.ttf) and OFL.txt
tools/
  CoreTests/       .NET test project for Core and the tests
  run-editmode-tests.sh
  build-android-dev.sh
Packages/manifest.json       Unity package list
ProjectSettings/ProjectVersion.txt   Unity editor version
```

## Content and localization

Content file: `Assets/Traceback/Content/Resources/traceback_content.json` (`schemaVersion` 1).

- `cards`: `id`, `nameKey`, `cost`, `effects` (kinds `damage`, `direct_damage`, `shield`, `draw`, `bandwidth`, each with `amount`), `trace`.
- `enemies`: `id`, `nameKey`, `maxIntegrity`, `intents` (kinds `attack`, `shield`, `trace`, each with `amount`). Intents repeat in the listed order.
- `nodes`: `id`, `nameKey`, `kind` (`start`, `branch`, `boss`), `enemy`, `next`. `startNode` names the entry node.
- `starterDeck` and `rewardPool`: lists of card ids.

Keep ids stable. Saved runs refer to card, enemy and node ids; a missing id makes Continue report unknown content. Every `nameKey` must exist in both languages. Validation errors name the field path, and `ContentTests` runs on the real file.

Text catalog: `Assets/Traceback/Content/Resources/traceback_text.json`, with top-level `en` and `fa` objects. Both must have the same keys and the same placeholders (for example `{0}`); `LocalizationTests` enforces this. Lookup falls back to English, then to a bracketed key. The Persian text is a draft and needs native-speaker review.

Persian rendering: `Core/Localization/PersianShaper` joins Persian letters into presentation forms and reorders left-to-right runs. `Presentation/App/Localizer` sets TMP `isRightToLeftText` on labels that contain Persian or Arabic script and passes their text through `PersianShaper.PrepareForRtlText`. Persian digits are handled by `Digits`. `FontCoverageTests` checks that every catalog character has a glyph in the font.

## Rules summary

All numbers come from `traceback_content.json`.

- **Integrity:** starts at 30 (`startIntegrity`). Reaching 0 ends the run.
- **Trace:** 0 to 100 (`traceMax`). Reaching 100 is Lockdown and ends the run.
- **Bandwidth:** each player turn sets Bandwidth to 3 (`turnBandwidth`); it is not carried over. Overclock adds Bandwidth up to the cap of 6 (`bandwidthCap`).
- **Draw:** 5 cards per turn (`drawPerTurn`). The hand holds at most 7 (`handCap`). When the draw pile is empty, the discard pile is shuffled into it.
- **End Turn:** the hand goes to the discard pile; the enemy's shield is cleared; the enemy carries out its current intent; Trace rises by 5 (`baseEndTurnTrace`) unless the run is already in Lockdown. The enemy's intent then advances in its cycle, and the next player turn begins (player shield is cleared, Bandwidth is set to 3, 5 cards are drawn).
- **Map:** `node.relay_gate` (start) leads to `node.glass_archive` or `node.signal_vault`. Choosing one locks the other for this run. Both lead to `node.mainframe` (boss). Defeating the boss wins the run.
- **Rewards:** after each non-boss enemy, 3 cards (`rewardChoiceCount`) are drawn at random from the reward pool. Taking one or skipping heals 4 Integrity (`rewardHeal`), up to the maximum.
- **Starter deck:** 4 `card.signal_spike`, 3 `card.mirror_shell`, 2 `card.cold_cache`, 1 `card.pulse_burst`.

| Card | Cost | Effect | Trace |
|---|---|---|---|
| `card.signal_spike` | 1 | damage 6 | +9 |
| `card.mirror_shell` | 1 | shield 6 | 0 |
| `card.cold_cache` | 1 | draw 1 | -12 |
| `card.pulse_burst` | 2 | damage 12 | +18 |
| `card.quiet_pulse` | 1 | damage 4 | +2 |
| `card.phase_cut` | 2 | direct damage 8 | +11 |
| `card.cooling_cycle` | 1 | shield 3 | -8 |
| `card.overclock` | 0 | bandwidth 1 | +7 |
| `card.echo_buffer` | 1 | shield 4, draw 1 | +2 |
| `card.deep_freeze` | 2 | shield 8 | -18 |

Reward pool: `card.quiet_pulse`, `card.phase_cut`, `card.cooling_cycle`, `card.overclock`, `card.echo_buffer`, `card.deep_freeze`.

| Enemy | Node | Integrity | Intent cycle |
|---|---|---|---|
| `enemy.gatekeeper` | `node.relay_gate` (start) | 26 | attack 6, trace 9, attack 9 |
| `enemy.mirror_daemon` | `node.glass_archive` (branch) | 32 | shield 7, attack 8, trace 12 |
| `enemy.pulse_warden` | `node.signal_vault` (branch) | 34 | attack 10, trace 8, attack 7 |
| `enemy.aegis_core` | `node.mainframe` (boss) | 48 | attack 8, trace 14, shield 8, attack 12 |

## Saves

The run is saved to one slot, `traceback_run.json`, in `Application.persistentDataPath`. Two companion files, `traceback_run.json.tmp` and `traceback_run.json.bak`, are used during writes. Typical locations, based on Unity's defaults for company and product `Traceback` (**not verified** here):

- Android: the app's data folder for `com.traceback.game` (the exact path depends on the Android version).
- Windows: `%USERPROFILE%\AppData\LocalLow\Traceback\Traceback`
- macOS: `~/Library/Application Support/Traceback/Traceback`
- Linux: `~/.config/unity3d/Traceback/Traceback`

Write strategy: the new JSON is written to `.tmp` and flushed to disk. If a save already exists, `.tmp` replaces it with the previous save kept as `.bak`; otherwise `.tmp` is moved into place. If the commit fails, the temp file is removed and the previous save remains (tested with a fake file system; see Known limitations for the copy fallback). On load, a missing target falls back to `.bak`; a target that exists but is invalid is reported and `.bak` is not used.

Continue is enabled for runs in Map, Combat or Reward. Otherwise the button is disabled and the reason is shown:

- No saved run: "No saved run."
- Run ended (Victory or Defeat): "Your last run has ended."
- Unsupported version: "Saved run is from an unsupported version."
- Unknown content: "Saved run uses unknown content."
- Damaged (malformed, or an invalid reference): "Saved run is damaged and can't be loaded."

Starting a new run asks for confirmation, because it erases the saved run.

Developer menu (Editor only): `Traceback/Dev/Delete Saved Run` deletes the three save files after confirmation; `Traceback/Dev/Open Save Folder` opens the folder.

## Determinism and seed reproduction

Randomness comes from `Core/Rng/DeterministicRng`, a SplitMix64 generator. Its state is saved with the run, so a loaded run continues the same sequence.

A new run uses the first of these seeds that is set:

1. The environment variable `TRACEBACK_SEED`, a whole number from 0 to 18446744073709551615. Set it in the environment before the Unity Editor starts.
2. The PlayerPrefs key `traceback.seed_override`, set with the Editor menu `Traceback/Dev/Set Seed Override...`. An empty value clears it.
3. Otherwise, a time-based seed.

The seed is shown on the result screen.

**Reproducible run (verified in core simulation only).** Seed 4, branch `node.glass_archive`, Careful policy: Victory in 35 commands over 11 player turns. This was verified by the core simulation test (`SimulationTests`), not by playing in Unity. The list is engine commands, not taps, and the repository has no in-editor replay tool. Source: `_orchestrator/outputs/S3.T7/simulation-log.txt`.

```
  1. SelectNode node.relay_gate
  2. PlayCard 5 card.mirror_shell
  3. PlayCard 2 card.signal_spike
  4. EndTurn
  5. PlayCard 10 card.pulse_burst
  6. PlayCard 1 card.signal_spike
  7. EndTurn
  8. PlayCard 10 card.pulse_burst
  9. ChooseReward 0
 10. SelectNode node.glass_archive
 11. PlayCard 10 card.pulse_burst
 12. PlayCard 4 card.signal_spike
 13. EndTurn
 14. PlayCard 7 card.mirror_shell
 15. PlayCard 5 card.mirror_shell
 16. EndTurn
 17. PlayCard 11 card.phase_cut
 18. PlayCard 1 card.signal_spike
 19. ChooseReward 0
 20. SelectNode node.mainframe
 21. PlayCard 6 card.mirror_shell
 22. PlayCard 5 card.mirror_shell
 23. EndTurn
 24. PlayCard 10 card.pulse_burst
 25. PlayCard 4 card.signal_spike
 26. EndTurn
 27. PlayCard 2 card.signal_spike
 28. PlayCard 3 card.signal_spike
 29. PlayCard 1 card.signal_spike
 30. EndTurn
 31. PlayCard 6 card.mirror_shell
 32. PlayCard 11 card.phase_cut
 33. EndTurn
 34. PlayCard 12 card.deep_freeze
 35. PlayCard 4 card.signal_spike
```

## Known limitations

- Unity-side code has never been compiled, opened or run here. Only the core and its tests were built and run, with `dotnet`.
- The Persian text is a draft and needs native-speaker review.
- The combat layout is tuned for 1080x1920 and needs an on-device check.
- Open Low items from the save review (`_orchestrator/outputs/REV-S3/findings.md`); the code was re-checked for this README and none is fixed:
  - F1: `SystemSaveFileSystem.ReplaceByCopy` deletes the target before moving the temp file, with no check that the temp file exists and no restore on failure. If the copy fallback runs and the move then fails, the new save is lost and the old one survives only in `.bak`.
  - F2: a `null` combat `node` or `enemy` is read as valid and only fails later as UnknownContent, not Malformed.
  - F3: several InvalidReference rules have no single-mutation test, so removing them would not fail any test.
  - F4: the copy fallback of `ReplaceByCopy` has no test, and no test covers two defects in one save (category order).
- No audio and no animations.

## Credits and licenses

- Vazirmatn (version 33.003, from the font file), by The Vazirmatn Project Authors, under the SIL Open Font License 1.1. License text: `Assets/Traceback/Fonts/OFL.txt`.
