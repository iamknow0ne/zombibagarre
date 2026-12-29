#!/bin/zsh
# The hero stays on the roof where he is while a wave comes: siege.sh wave seconds step -> Captures/siege.jpg, half from above, half over the shoulder
cd "$(dirname "$0")/../../../.."; setopt nonomatch; G=Assets/ZB/Editor/Game/gd.sh; rm -f Captures/join/si*.jpg; zsh $G GameDev.Alone >/dev/null; zsh $G GameDev.God >/dev/null; [[ $1 != 0 ]] && zsh $G "GameDev.Jump $1"
for i in {1..6}; do sleep $2; zsh $G "GameDev.View $([[ $((i % 2)) == 1 ]] && echo top || echo shoulder)" >/dev/null; sleep 1.2; zsh $G "Ui.UiDev.Frame Captures/join/si$i.jpg" >/dev/null; zsh $G GameDev.Foes | awk '{print $1,$2}' | sort | uniq -c | tr "\n" ";"; zsh $G "get Hero.I.Pos"; done; sleep 2
cd Captures; ffmpeg -loglevel error -y -start_number 1 -i "join/si%d.jpg" -vf "scale=960:-2,tile=2x3" -frames:v 1 -update 1 siege.jpg; ls siege.jpg
