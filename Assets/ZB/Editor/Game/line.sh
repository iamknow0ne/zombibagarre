#!/bin/zsh
# One throw in twelve small stills: line.sh view x z yaw -> Captures/line.jpg
cd "$(dirname "$0")/../../../.."; setopt nonomatch; G=Assets/ZB/Editor/Game/gd.sh; rm -f Captures/tt*.jpg
zsh $G "GameDev.Hook true" >/dev/null; zsh $G "GameDev.At $2 $3 $4" >/dev/null; zsh $G "GameDev.View $1" >/dev/null; sleep 3; zsh $G "GameDev.Strip tt 12 5" >/dev/null; zsh $G "GameDev.Fly $4"; sleep 4
cd Captures; ffmpeg -loglevel error -y -pattern_type glob -i "tt[0-9]*.jpg" -vf "scale=640:-2,tile=4x3" -frames:v 1 -update 1 line.jpg; rm -f tt*.jpg
