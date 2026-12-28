#!/bin/zsh
# game.sh [town]   the whole game, not only the town, in the workshop: opens its scene, builds the town named and waits for the menu. Afterwards: look.sh do "Bot.Go both carbine .8", "GameDev.State"
cd "$(dirname $0)/../.."; L=Tools/world/look.sh; export WAIT=1200; n=$(grep -c "TOWN ready" Logs/zb_editor.log); zsh $L ed stop | head -1; sleep 1; zsh $L refresh; zsh $L ed game | head -1; echo ${1:-port-des-cendres} > Temp/town.txt; zsh $L ed play | head -1; sleep 5
for i in $(seq 1 300); do grep -q "TOWN ready" Logs/zb_editor.log && [ $(grep -c "TOWN ready" Logs/zb_editor.log) -gt $n ] && break; sleep 2; done; sleep 12; echo PLAYING; touch /tmp/zbp_seen
