#!/bin/zsh
# Would these scripts compile in the browser project? Applies its list of changes (Tools/patches.py) to a copy in /tmp and compiles with ZB_WEB. The browser project is only read.
cd "$(dirname $0)/../.."; WEB=${1:-$HOME/vibecoding/ZombieBagarre-web}; T=/tmp/zbw_web; rm -rf $T; mkdir -p $T; python3 - $WEB $PWD $T <<'E'
import os, re, sys
W, M, T = [a + '/' for a in sys.argv[1:4]]; ns = {}; exec(open(W + 'Tools/patches.py').read(), ns); mine = {f for _, _, fs in os.walk(W + 'Assets/Web/Scripts') for f in fs if f.endswith('.cs')}
skip = {'CastDev.cs', 'ArmsDev.cs', 'AudioDev.cs', 'FxDev.cs', 'WorldDev.cs', 'WorldRemote.cs', 'FilmLens.cs'}
for d, _, fs in os.walk(M + 'Assets/ZB/Scripts'):
    for f in fs:
        if not f.endswith('.cs') or f in skip or f in mine: continue
        t = open(d + '/' + f, encoding='utf8').read()
        for rx, to, least in ns['PATCHES'].get(f, []) + ns['PATCHES'].get(os.path.basename(d) + '/' + f, []):
            t, n = re.subn(rx, to, t, flags=re.S)
            if n < least: print('PATCH NO LONGER FITS', f, rx[:70])
        open(T + os.path.basename(d) + '_' + f, 'w', encoding='utf8').write(t)
E
U=/Applications/Unity/Hub/Editor/6000.5.1f1/Unity.app/Contents; S=$U/Resources/Scripting; DN=$S/DotNetSdk/dotnet; CSC=$(ls $S/DotNetSdk/sdk/*/Roslyn/bincore/csc.dll | head -1); R=$T/a.rsp
{ echo "-target:library -nologo -nostdlib+ -noconfig -langversion:latest -unsafe -warn:0 -define:ZB_WEB;UNITY_WEBGL;UNITY_EDITOR;UNITY_6000_0_OR_NEWER;ENABLE_INPUT_SYSTEM"; for d in $S/Managed/UnityEngine/*.dll; do echo "-r:$d"; done; for d in $WEB/Library/ScriptAssemblies/*.dll; do case $d in *Assembly-CSharp*) ;; *) echo "-r:$d";; esac; done; ls $WEB/Library/PackageCache/com.unity.nuget.newtonsoft-json*/Runtime/Newtonsoft.Json.dll | head -1 | sed 's/^/-r:/'; find $S/NetStandard -name '*.dll' | grep -v Extensions | sed 's/^/-r:/'; } > $R
$DN $CSC @$R -out:$T/web.dll $T/*.cs $(find $WEB/Assets/Web/Scripts -name '*.cs') | grep error | sort -u | head -20 | cut -c1-260; [ -f $T/web.dll ] && echo "compiles for the browser"; rm -rf $T
