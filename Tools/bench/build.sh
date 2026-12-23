#!/bin/bash
cd "${NB:?folder with src/ bench/ out/}"
D="/Applications/Unity/Hub/Editor/6000.7.1f1/Unity.app/Contents/Resources/Scripting/DotNetSdk"
R=$(ls -d "$D"/packs/Microsoft.NETCore.App.Ref/*/ref/net* 2>/dev/null | head -1); [ -z "$R" ] && R="$D/shared/Microsoft.NETCore.App/10.0.11"
refs=(); for f in "$R"/System*.dll "$R"/mscorlib.dll "$R"/netstandard.dll; do case "$f" in *Native*) ;; *) refs+=("-r:$f");; esac; done
[ -f "$R/System.Private.CoreLib.dll" ] && refs+=("-r:$R/System.Private.CoreLib.dll")
O=${1:-bench}
DOTNET_CLI_TELEMETRY_OPTOUT=1 "$D/dotnet" "$D/sdk/10.0.303/Roslyn/bincore/csc.dll" -nologo -noconfig -nostdlib -o+ -nowarn:0649,1701,1702,0660,0661 ${DEF:+-define:$DEF} -out:out/$O.dll "${refs[@]}" ${SRC:-src}/*.cs bench/Main.cs bench/Shim.cs bench/ParkCheck.cs || exit 1
echo '{"runtimeOptions":{"tfm":"net10.0","framework":{"name":"Microsoft.NETCore.App","version":"10.0.11"},"configProperties":{"System.GC.Concurrent":false}}}' > out/$O.runtimeconfig.json
