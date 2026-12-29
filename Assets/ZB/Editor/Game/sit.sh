#!/bin/zsh
# The same as Tools/sit.sh, but in the editor without a window (no app build needed): sit.sh town roofs wave [view] -> Captures/sit_<town>_<wave>.txt
cd "$(dirname "$0")/../../../.."; Q=Assets/ZB/Editor/Game/gd.sh; zsh Assets/ZB/Editor/Game/town.sh $1 >/dev/null; zsh $Q "GameDev.Hook true" >/dev/null; zsh $Q "GameDev.Fast true" >/dev/null; zsh $Q "GameDev.Blind true"; zsh $Q "GameDev.View ${4:-top}" >/dev/null; zsh $Q "Trials.Sit $2 $3"
for i in {1..700}; do sleep 5; r=$(zsh $Q "get Trials.report"); [[ $r != "no answer" ]] && print -r -- "$r" > Captures/sit_$1_$3_$2.txt; [[ $(zsh $Q "get Trials.running") == *False* ]] && break; done; echo "$1 wave $3"; cat Captures/sit_$1_$3_$2.txt; zsh $Q "GameDev.Fast false" >/dev/null; zsh $Q "GameDev.Blind false" >/dev/null
