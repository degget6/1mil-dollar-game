#!/bin/bash
# Compiles the generator of the cities without Unity into $PV/out/city.dll, see README.md
export T="$(cd "$(dirname "$0")" && pwd)"; export ROOT="$(cd "$T/../.." && pwd)" PV=${PV:-/tmp/pv}; mkdir -p "$PV/src" "$PV/out"; cd "$PV"; [ -f out/glyphs.txt ] || python3 "$T/glyphs.py" || exit 1; python3 "$T/gen.py" || exit 1; E="$ROOT/Assets/City/Editor"; D=/usr/lib/dotnet; R=$(ls -d $D/packs/Microsoft.NETCore.App.Ref/*/ref/net* 2>/dev/null|head -1); [ -z "$R" ] && R=$D/shared/Microsoft.NETCore.App/10.0.16
refs=(); for f in $R/System*.dll $R/mscorlib.dll $R/netstandard.dll; do case $f in *Native*);; *) refs+=(-r:$f);; esac; done; [ -f $R/System.Private.CoreLib.dll ] && refs+=(-r:$R/System.Private.CoreLib.dll)
dotnet $D/sdk/10.0.116/Roslyn/bincore/csc.dll -nologo -noconfig -nostdlib -o+ -nowarn:0649,1701,1702,0660,0661,0169,0414 -out:out/city.dll "${refs[@]}" "$T"/shim/*.cs src/*.cs "$ROOT/Assets/Scripts/Core/CityMap.cs" "$ROOT/Assets/Scripts/Core/TramWay.cs" $(ls $E/*.cs | grep -v "CityGenerator.cs\|Shots.cs") || exit 1
echo '{"runtimeOptions":{"tfm":"net10.0","framework":{"name":"Microsoft.NETCore.App","version":"10.0.0"}}}' > out/city.runtimeconfig.json
