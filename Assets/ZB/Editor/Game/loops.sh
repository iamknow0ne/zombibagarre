#!/bin/zsh
# The whole road (last wave, extraction, victory, endless, death, restart, menu) in both towns, then the survivors' stories.
cd "$(dirname "$0")/../../../.."; G=Assets/ZB/Editor/Game/gd.sh
over() { for i in {1..$1}; do sleep 3; [[ $(zsh $G "get Trials.running") == *False* ]] && break; done; echo "== $2"; zsh $G "get Trials.report"; }
for t in saint-roch port-des-cendres; do zsh Assets/ZB/Editor/Game/town.sh $t; zsh $G Trials.Quit; sleep 2; zsh $G Trials.Loop; over 200 $t; done
zsh $G Trials.Quit; sleep 2; zsh $G Trials.Story; over 60 stories; zsh $G Trials.Quit
