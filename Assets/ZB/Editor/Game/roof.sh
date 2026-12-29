#!/bin/zsh
# Up to a roof in stills, from above and over the shoulder: roof.sh x z -> Captures/roofs.jpg (line, flight, landing, standing)
cd "$(dirname "$0")/../../../.."; setopt nonomatch; G=Assets/ZB/Editor/Game/gd.sh; rm -f Captures/roof[TS]*.jpg
for v in "top T" "shoulder S"; do a=(${=v}); zsh $G "Trials.Roof $a[1] $1 $2 roof$a[2]" >/dev/null; for i in {1..30}; do sleep 1; [[ $(zsh $G "get Trials.running") == *False* ]] && break; done; zsh $G "get Trials.report"; done; sleep 1
cd Captures; for v in T S; do ffmpeg -loglevel error -y -i roof${v}03.jpg -i roof${v}04.jpg -i roof${v}05.jpg -i roof${v}_up.jpg -filter_complex "[0]scale=960:-2[a];[1]scale=960:-2[b];[2]scale=960:-2[c];[3]scale=960:-2[d];[a][b]hstack[x];[c][d]hstack[y];[x][y]vstack" -frames:v 1 -update 1 strip$v.jpg; done; ls strip?.jpg
