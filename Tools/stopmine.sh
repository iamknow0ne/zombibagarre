#!/bin/zsh
# Stops what these tools started for this project: background lines, the seated or playing app. Never anything else.
cd "$(dirname "$0")/.."; for i in 1 2; do P=$(ps axo pid,command | grep -E "zsh -c G=Assets/ZB/Editor/Game/gd.sh|zsh Tools/(sit|nights|round).sh|zsh Assets/ZB/Editor/Game/(sit|climb|siege|roof|line|town).sh|$PWD/Builds/(Trial|New)/Zombie Bagarre.app/Contents/MacOS" | grep -v grep | awk '{print $1}'); [[ -n $P ]] && kill ${=P}; sleep .5; done; echo stopped
