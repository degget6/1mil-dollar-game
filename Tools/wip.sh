#!/bin/bash
# Copies unfinished work of helpers from the temp folder (cleared by a restart) to Logs/wip, which survives. Only small sources, no generated files.
S=/private/tmp/claude-501/s/778601840035/scratchpad; O="/Users/bogdanvasylenko/Desktop/1mil dollar game/Logs/wip"; mkdir -p "$O"
for c in city city3; do rsync -a --exclude Generated "$S/$c/Assets/City/" "$O/$c-City/"; mkdir -p "$O/$c-View"; cp "$S/$c/Assets/Scripts/View/"{FerrisWheel,LevelDoor}*.cs* "$O/$c-View/" 2>/dev/null; done
rsync -a --exclude bin --exclude obj --exclude '*.dll' "$S/next/" "$O/next/"; du -sh "$O"; pmset -g batt | tail -1
