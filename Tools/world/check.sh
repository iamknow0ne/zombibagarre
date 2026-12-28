#!/bin/zsh
# Compiles the game scripts (and the editor ones) outside the editor, in a few seconds, to catch mistakes early. Prints errors only.
cd "$(dirname $0)/../.."; U=/Applications/Unity/Hub/Editor/6000.5.1f1/Unity.app/Contents
S=$U/Resources/Scripting; DN=$S/DotNetSdk/dotnet; CSC=$(ls $S/DotNetSdk/sdk/*/Roslyn/bincore/csc.dll | head -1); M=$S/Managed; N=$S/NetStandard
R=/tmp/zbw_check.rsp; { echo "-target:library -nologo -nostdlib+ -noconfig -langversion:latest -unsafe -nowarn:0618,0649,0169,0414,0067,1701,1702,0108 -warn:0"; echo "-define:UNITY_EDITOR;UNITY_6000_0_OR_NEWER;UNITY_STANDALONE_OSX;ENABLE_INPUT_SYSTEM"
for d in $M/UnityEngine/*.dll; do echo "-r:$d"; done; for d in Library/ScriptAssemblies/*.dll; do case $d in *Assembly-CSharp*) ;; *) echo "-r:$d";; esac; done; ls Library/PackageCache/com.unity.nuget.newtonsoft-json*/Runtime/Newtonsoft.Json.dll | sed 's/^/-r:/'; find $N -name '*.dll' | grep -v Extensions | sed 's/^/-r:/'; } > $R
$DN $CSC @$R -out:/tmp/zbw_game.dll $(find Assets/ZB/Scripts -name '*.cs') | grep error | sort -u | head -${1:-30} | cut -c1-240
[ -f /tmp/zbw_game.dll ] && $DN $CSC @$R -r:/tmp/zbw_game.dll -out:/tmp/zbw_ed.dll $(find Assets/ZB/Editor -name '*.cs') | grep error | sort -u | head -10 | cut -c1-240
echo checked
