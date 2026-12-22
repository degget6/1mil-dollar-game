#!/bin/bash
cd /private/tmp/claude-501/s/778601840035/scratchpad/balance
nice -n 10 "/Applications/Unity/Hub/Editor/6000.7.1f1/Unity.app/Contents/Resources/Scripting/DotNetSdk/dotnet" out/${DLL:-bench}.dll "$@"
