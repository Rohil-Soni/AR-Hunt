#!/usr/bin/env bash
# Records the phone's Unity / Vuforia log while you test (see docs/TEST_PLAN.md).
# Usage: tools/logcat.sh   (phone connected over USB with USB debugging on; Ctrl+C to stop)
set -euo pipefail
ADB="${ADB:-adb}"
command -v "$ADB" >/dev/null 2>&1 || ADB="$HOME/Unity/Hub/Editor/6000.3.23f1/Editor/Data/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb"
out="logcat_$(date +%Y%m%d_%H%M).txt"
"$ADB" logcat -c
echo "Recording to $out (Ctrl+C to stop)"
"$ADB" logcat -v time Unity:V Vuforia:V AndroidRuntime:E '*:S' | tee "$out"
