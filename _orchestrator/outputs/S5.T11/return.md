TASK: S5.T11
STATUS: DONE
SUMMARY: Added the hand-authored entry scene with fixed GUIDs, GameApp.cs.meta, EditorBuildSettings.asset, CameraBootstrap, the editor scripts (ProjectSetup, ProjectSetupAuto, BuildCommands, DevTools) and the two tools/*.sh scripts. Nothing could be compiled or opened here (no Unity), so the C# and YAML were only re-read, not built.
VALIDATION: cd /home/developer/projects/games && grep -q ... && python3 -I _orchestrator/checks/ui_check.py . ; echo "exit=$?" -> exit=0; last lines: "PASS C# 9 compatible (no file-scoped namespaces, records, init, required)" / "RESULT: PASS". Also ran dotnet test tools/CoreTests: Passed 116, Failed 0.
CHECKS:
- scene, meta and build-settings files exist with fixed GUIDs; scene m_Script guid matches GameApp.cs.meta: pass - grep in VALIDATION succeeded
- setup idempotent: pass (by code review only, not run) - scene created only if file missing (additive scene, user's open scene untouched); build settings rewritten only if our scene is not exactly once/first/enabled, other scenes kept after it; font asset never overwritten, created only if file missing; player settings set only when different
- build command handles missing Android support and batch exit codes: pass (by review only) - IsBuildTargetSupported check, error log, exit 2 in batch; build failure exit 1; success logs APK path (exit 0 in batch)
- ui_check.py passes and Core tests still pass: pass - RESULT: PASS; 116 tests passed
FLAGS:
F1 | Decision: buildAppBundle must be false for an APK | Chose: BuildAndroidDevelopment sets EditorUserBuildSettings.buildAppBundle = false if it is true | Other options: leave it and fail/produce an AAB | If wrong: remove those 3 lines in BuildCommands.cs
F2 | Decision: Seed override window input rules | Chose: accepts only empty (clears) or a base-10 ulong (same parse as GameApp.TryParseSeed); otherwise Save is disabled with a warning | Other options: store any text | If wrong: relax validation in DevTools.cs SeedOverrideWindow
F3 | Decision: BuildCommands runs ProjectSetup.Run() first if IsComplete() is false (batch mode may start before delayCall) | Chose: yes, idempotent | Other options: fail if scene missing | If wrong: remove that call
F4 | Decision: scripts cd to the repo root and mkdir Logs before launching Unity | Chose: yes, and exit with Unity's code after printing it | Other options: require running from root | If wrong: edit tools/*.sh
F5 | Decision: DevTools "Delete Saved Run" file names | Chose: traceback_run.json, traceback_run.json.tmp, traceback_run.json.bak (matches SaveTests/GameApp) | Other options: other suffix forms | If wrong: edit SaveFileNames in DevTools.cs
F6 | Decision: scene YAML SceneRoots block (type 1660057539) and RenderSettings/LightmapSettings serializedVersion values written from memory of Unity 6 format | Chose: include as specified | Other options: omit SceneRoots | If wrong: Unity may re-save the scene on open; ProjectSetup would not recreate it (file exists)
F7 | Decision: ProjectSetupAuto class is internal (brief says static class) | Chose: internal static | Other options: public | If wrong: change modifier
QUESTIONS: none
SUSPECT: none
FILES: Assets/Traceback/Scenes/Traceback.unity; Assets/Traceback/Scenes/Traceback.unity.meta; Assets/Traceback/Presentation/App/GameApp.cs.meta; Assets/Traceback/Presentation/App/CameraBootstrap.cs; ProjectSettings/EditorBuildSettings.asset; Assets/Traceback/Editor/ProjectSetup.cs; Assets/Traceback/Editor/ProjectSetupAuto.cs; Assets/Traceback/Editor/BuildCommands.cs; Assets/Traceback/Editor/DevTools.cs; tools/run-editmode-tests.sh; tools/build-android-dev.sh; _orchestrator/outputs/S5.T11/return.md. Temporary tools/CoreTests/bin and obj (created by dotnet test) were removed.
