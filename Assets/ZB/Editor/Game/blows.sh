#!/bin/zsh
# Hand weapons: when the blow hurts against when the body lands it, and one-frame taps. blows.sh weapon...
cd "$(dirname "$0")/../../../.."; G=Assets/ZB/Editor/Game/gd.sh
over() { for i in {1..90}; do sleep 2; [[ $(zsh $G "get Trials.running") == *False* ]] && break; done; zsh $G "get Trials.report"; }
for w in $*; do zsh $G "Trials.Swing $w" >/dev/null; over; done; zsh $G "Trials.Go inputs" >/dev/null; over
