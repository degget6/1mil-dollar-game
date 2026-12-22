#!/bin/zsh
# usage: mock.sh out.png [?hurt]   renders mock.html (sprites at in-game size, real 9-slicing) 1600x1000
cd "${0:A:h}"; T=$(mktemp -d) || exit 1
"/Applications/Google Chrome.app/Contents/MacOS/Google Chrome" --headless=new --user-data-dir="$T/p" --no-first-run --disable-gpu --hide-scrollbars --allow-file-access-from-files --window-size=1600,1090 --screenshot="$T/o.png" "file://${PWD// /%20}/mock.html$2" >/dev/null 2>&1 &
PID=$!; for i in {1..30}; do sleep 1; [[ -s "$T/o.png" ]] && sleep 1 && break; done; kill $PID 2>/dev/null; wait $PID 2>/dev/null; mv "$T/o.png" "$1"; rm -rf "${T:?}"
