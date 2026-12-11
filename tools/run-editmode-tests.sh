#!/usr/bin/env bash
# Runs the Unity EditMode tests from the repository root.
cd "$(dirname "$0")/.." || exit 1
mkdir -p Logs
"${UNITY_PATH:?set UNITY_PATH to the Unity 6000.3.30f1 editor binary}" -batchmode -nographics -projectPath "$(pwd)" -runTests -testPlatform EditMode -testResults Logs/editmode-results.xml -logFile Logs/editmode.log
code=$?
echo "exit code: $code"
exit "$code"
