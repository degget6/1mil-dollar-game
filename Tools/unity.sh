#!/bin/bash
# Runs a static editor method in batch mode, one Unity at a time. Usage: Tools/unity.sh Class.Method logname [project] [extra args]
P="${3:-$(cd "$(dirname "$0")/.." && pwd)}"; L="$P/Logs/$2.log"; mkdir -p "$P/Logs"
until mkdir /tmp/night_unity.lock 2>/dev/null; do sleep 2; done
trap 'rmdir /tmp/night_unity.lock' EXIT
while "$(dirname "$0")/owner.sh"; do sleep 20; done # the owner is playing: wait
/Applications/Unity/Hub/Editor/6000.7.1f1/Unity.app/Contents/MacOS/Unity -batchmode -projectPath "$P" -executeMethod "$1" -logFile "$L" "${@:4}"
R=$?; echo "exit $R"
grep -E "error CS|Shader error|Exception|^NIGHT|Aborting" "$L" | sort -u | head -40
exit $R
