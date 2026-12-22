#!/bin/bash
cd "${NB:?folder with src/ bench/ out/}"
nice -n 10 "/Applications/Unity/Hub/Editor/6000.7.1f1/Unity.app/Contents/Resources/Scripting/DotNetSdk/dotnet" out/${DLL:-bench}.dll "$@"
