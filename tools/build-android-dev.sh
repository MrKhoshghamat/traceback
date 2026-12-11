#!/usr/bin/env bash
# Builds the Android development APK (Builds/Android/Traceback-dev.apk) from the repository root.
cd "$(dirname "$0")/.." || exit 1
mkdir -p Logs
"${UNITY_PATH:?set UNITY_PATH to the Unity 6000.3.30f1 editor binary}" -quit -batchmode -projectPath "$(pwd)" -executeMethod Traceback.EditorTools.BuildCommands.BuildAndroidDevelopment -logFile Logs/android-build.log
code=$?
echo "exit code: $code"
exit "$code"
