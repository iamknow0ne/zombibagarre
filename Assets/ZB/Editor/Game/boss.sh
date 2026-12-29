#!/bin/zsh
# One move of the Dredger in three stills, from one view: boss.sh view move first-wait step -> Captures/join/boss_<view>_<move>.jpg
cd "$(dirname "$0")/../../../.."; G=Assets/ZB/Editor/Game/gd.sh; $G "GameDev.View $1" >/dev/null; $G "GameDev.Boss $2" >/dev/null; sleep ${3:-.4}
for i in 1 2 3; do $G "Ui.UiDev.Frame Captures/join/b$i.jpg" >/dev/null; sleep ${4:-.35}; done; sleep 1.5
cd Captures/join; ffmpeg -loglevel error -y -i b1.jpg -i b2.jpg -i b3.jpg -filter_complex "[0]scale=760:-2[a];[1]scale=760:-2[b];[2]scale=760:-2[c];[a][b][c]hstack=3" -frames:v 1 -update 1 boss_$1_$2.jpg; ls boss_$1_$2.jpg
