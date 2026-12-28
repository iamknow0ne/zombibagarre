#!/bin/zsh
# start this copy's own editor without a window; answers to Tools/Cast/run.py
cd "$(dirname $0)/../.."; rm -f Temp/UnityLockfile Tools/out/run.txt
UNITY_MCP_ALLOW_BATCH=1 python3 Tools/Cast/bg.py /dev/null /Applications/Unity/Hub/Editor/6000.5.1f1/Unity.app/Contents/MacOS/Unity -batchmode -projectPath "$PWD" -accept-apiupdate -logFile "$PWD/Logs/zb_editor.log" > Logs/zb_editor.pid
