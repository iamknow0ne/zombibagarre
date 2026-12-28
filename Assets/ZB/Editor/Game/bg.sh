#!/bin/zsh
# Runs a line of shell in the background, detached; its output goes to Logs/bg.txt.
cd "$(dirname "$0")/../../../.."; rm -f Logs/bg.done; python3 -c "import subprocess,sys; subprocess.Popen(['/bin/zsh','-c','G=Assets/ZB/Editor/Game/gd.sh; S=Assets/ZB/Editor/Game/sheet.sh; '+sys.argv[1]+'; touch Logs/bg.done'],stdout=open('Logs/bg.txt','w'),stderr=subprocess.STDOUT,stdin=subprocess.DEVNULL,start_new_session=True)" "$1"
