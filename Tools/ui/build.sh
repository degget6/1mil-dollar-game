#!/bin/zsh
# usage: build.sh [name regex]   renders kit.html in headless Chrome -> Assets/Resources/UI/*.png
H="${0:A:h}"; T=$(mktemp -d) || exit 1; OUT="${H:h:h}/Assets/Resources/UI"; cd "$H"; mkdir -p "$OUT"
"/Applications/Google Chrome.app/Contents/MacOS/Google Chrome" --headless=new --user-data-dir="$T/p" --no-first-run --disable-gpu --allow-file-access-from-files --timeout=300000 --dump-dom "file://${PWD// /%20}/kit.html?$1" > "$T/dom" 2>"$T/err" &
PID=$!; for i in {1..300}; do sleep 1; grep -q '</html>' "$T/dom" && break; kill -0 $PID 2>/dev/null || break; done; kill $PID 2>/dev/null; wait $PID 2>/dev/null
node -e 'const fs=require("fs"),d=fs.readFileSync(process.argv[1],"utf8");let n=0;for(const m of d.matchAll(/<i id="(\w+)">([^<]+)<\/i>/g)){fs.writeFileSync(process.argv[2]+"/"+m[1]+(m[2].startsWith("/9j")?".jpg":".png"),Buffer.from(m[2],"base64"));n++}console.log(n+" files");if(!n){console.log(d.slice(0,500));process.exit(1)}' "$T/dom" "$OUT"; R=$?; rm -rf "${T:?}"; exit $R
