#!/bin/bash
# Runs the test build (APP=path of another one) with the bot, silent and without a window (WINDOW=-window shows one, LIMIT=seconds before it is stopped). Usage: Tools/play.sh outname [probe args...]. Pictures and report.txt go to Logs/probe/outname
"$(dirname "$0")/owner.sh" && { echo "the owner is playing: not started"; exit 3; }
P="$(cd "$(dirname "$0")/.." && pwd)"; O="$P/Logs/probe/$1"; mkdir -p "$O"; rm -f "$O"/*.png "$O"/keys.txt "$O"/report.txt "$O"/night.meta; shift
X=$(ls -d "$P/${APP:-Builds/test/Vesper Last Night.app}/Contents/MacOS/"*); "$X" ${WINDOW:--batchmode} -probe "$O" "$@" -screen-width 1920 -screen-height 1080 -screen-fullscreen 0 -logFile "$O/player.log" > /dev/null & PID=$!
for i in $(seq 1 ${LIMIT:-150}); do sleep 1; kill -0 $PID 2>/dev/null || break; done; kill $PID 2>/dev/null && { echo "had to stop it"; sleep 3; kill -9 $PID 2>/dev/null; }
cat "$O/report.txt" 2>/dev/null; grep -iE "exception|error|no sprite" "$O/player.log" | sort | uniq -c | head -20; ls "$O"
