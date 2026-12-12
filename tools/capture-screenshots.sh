#!/usr/bin/env bash
# Renders the Traceback screens to PNG files under a virtual display. Run from anywhere; set UNITY_PATH.
cd "$(dirname "$0")/.." || exit 1
mkdir -p Logs/screenshots
xvfb-run -a -s "-screen 0 1280x1024x24" "${UNITY_PATH:?set UNITY_PATH to the Unity 6000.3.30f1 editor binary}" -batchmode -projectPath "$(pwd)" -runTests -testPlatform PlayMode -testFilter Traceback.Tests.LayoutScreenshots -testResults Logs/screenshots-results.xml -logFile Logs/screenshots.log
code=$?
echo "exit code: $code"
echo "PNG count: $(ls Logs/screenshots/*.png 2>/dev/null | wc -l)"
exit "$code"
