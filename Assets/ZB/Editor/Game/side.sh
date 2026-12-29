#!/bin/zsh
# Like bg.sh, for the editor while the app plays its nights: output in Logs/side.txt, last line "fin". Starts the editor if it is not up.
cd "$(dirname "$0")/../../../.."; python3 -c "import subprocess,sys; subprocess.Popen(['/bin/zsh','-c','G=Assets/ZB/Editor/Game/gd.sh; '+sys.argv[1]+'; echo fin'],stdout=open('Logs/side.txt','w'),stderr=subprocess.STDOUT,stdin=subprocess.DEVNULL,start_new_session=True)" "$1"
