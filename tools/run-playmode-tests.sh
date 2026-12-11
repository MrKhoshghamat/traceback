#!/usr/bin/env bash
# Runs the Unity PlayMode tests from the repository root.
cd "$(dirname "$0")/.." || exit 1
mkdir -p Logs
"${UNITY_PATH:?set UNITY_PATH to the Unity 6000.3.30f1 editor binary}" -batchmode -nographics -projectPath "$(pwd)" -runTests -testPlatform PlayMode -testResults Logs/playmode-results.xml -logFile Logs/playmode.log
code=$?
echo "exit code: $code"
exit "$code"
