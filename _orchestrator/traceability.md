# Traceability - Traceback

| Requirement | Source | Tasks | Output files | Status |
|---|---|---|---|---|
| R1 Unity 6 LTS, uGUI + TMP, recorded version | brief §2.4, D5 | S1.T1, S5.T12 | ProjectSettings/ProjectVersion.txt, Packages/manifest.json, README.md | Done (version selected, not verified) |
| R2 Runnable entry scene in build settings; idempotent generator | brief §2.5, D7 | S5.T11 | Assets/Traceback/Scenes/Traceback.unity, ProjectSettings/EditorBuildSettings.asset, Assets/Traceback/Editor/ProjectSetup*.cs | Done (not opened in Unity) |
| R3 Run flow and states, branch lock | brief §3 | S2.T5, S4.T8, S4.T9, S3.T7 | Core/Rules/RunEngine.cs, Presentation/App, UI/Screens | Done (core-verified: RunTests, SimulationTests) |
| R4 Combat rules | brief §4 | S2.T4, S2.T5 | Core/Rules/CombatRules.cs | Done (CombatTests, RunTests) |
| R5 Content tables in editable data with stable IDs | brief §5 | S1.T2 | Content/Resources/traceback_content.json, Core/Content | Done (ContentTests) |
| R6 Plain C# core, commands, events, text catalog, deterministic RNG, single command path | brief §6 | S1.T2, S1.T3, S2.T4, S2.T5, S4.T8 | Core/**, Presentation/App/GameApp.cs | Done (tests + ui_check) |
| R7 Versioned save, atomic commit, validation, New Run confirm, finished runs can't Continue | brief §7 | S3.T6, S4.T8, S4.T9 | Core/Save/**, GameApp.cs, MainMenuScreen.cs | Done (SaveTests; independent review 0H/0M/4L, F1 fixed) |
| R8 Screens, input, aesthetic, preview, Lockdown warning, tutorial, safe area, 9:16/9:20 | brief §8 | S4.T9, S4.T10 | Presentation/UI/** | Implemented; on-screen checks not executed (no Unity) |
| R9 Edit Mode coverage table, tests run, smoke tests, APK | brief §9 | S1-S3 tests, S5.T11 scripts | Tests/EditMode/*.cs, tools/*.sh | Core tests run under dotnet; Unity Edit Mode run, editor smoke test and APK not executed (no Unity) |
| R10 README and final summary | brief §10, D3 | S5.T12, delivery | README.md | Done |
| R11 Zero attribution | brief §1 | all; delivery sweep | repository | Done (sweep at delivery) |
| R12 Persian users; English and Persian | user 2026-12-11 | S1.T3, S4.T9 | Core/Localization, traceback_text.json, Fonts/ | Done (Persian text needs native review) |
| I1 Persian shaping and font | implied by R12 | S1.T3, S4.T9 | PersianShaper.cs, FontCoverageTests.cs, Vazirmatn | Done (tests) |
| I2 Language setting outside the run save | implied | S4.T8 | GameApp.cs (PlayerPrefs) | Done |
| I3 JSON in Unity and .NET | implied | S1.T2 | Core/Json | Done |
