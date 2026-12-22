#!/bin/zsh
# usage: sheet.sh out.png "regex" "cell heights" width height   contact sheet on dark violet
cd "${0:A:h}"; U="${0:A:h:h:h}/Assets/Resources/UI"; T=$(mktemp -d) || exit 1
{ echo "<meta charset=utf-8><body style='margin:12px;background:linear-gradient(#241c42,#3a2650);font:10px sans-serif;color:#cbb'>"; for s in ${=3}; do for f in "$U"/*.png; do n=${f:t:r}; [[ $n =~ $2 ]] && echo "<span style='display:inline-block;text-align:center;margin:4px'><img src='file://${f// /%20}' height=$s><br>$([[ $s -gt 60 ]] && echo $n)</span>"; done; echo "<hr>"; done } > "$T/s.html"
"/Applications/Google Chrome.app/Contents/MacOS/Google Chrome" --headless=new --user-data-dir="$T/p" --no-first-run --disable-gpu --hide-scrollbars --allow-file-access-from-files --window-size=$4,$5 --screenshot="$T/o.png" "file://$T/s.html" >/dev/null 2>&1 &
PID=$!; for i in {1..30}; do sleep 1; [[ -s "$T/o.png" ]] && sleep 1 && break; done; kill $PID 2>/dev/null; wait $PID 2>/dev/null; mv "$T/o.png" "$1"; rm -rf "${T:?}"
