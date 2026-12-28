#!/bin/zsh
# Starts this project's own editor without a window and waits until Remote.cs answers. zb.py down closes it.
cd "$(dirname "$0")/../../../.."; mkdir -p Logs Captures
if [[ -f Logs/zb_editor.pid ]] && kill -0 $(cat Logs/zb_editor.pid) 2>/dev/null; then echo already up; exit; fi
rm -f Temp/UnityLockfile
python3 - <<'P'
import os, subprocess
p = os.getcwd(); e = dict(os.environ, UNITY_MCP_ALLOW_BATCH='1'); n = subprocess.DEVNULL
c = ['/Applications/Unity/Hub/Editor/6000.5.1f1/Unity.app/Contents/MacOS/Unity', '-batchmode', '-projectPath', p, '-accept-apiupdate', '-logFile', p + '/Logs/zb_editor.log']
open('Logs/zb_editor.pid', 'w').write(str(subprocess.Popen(c, env=e, start_new_session=True, stdin=n, stdout=n, stderr=n).pid))
P
