#!/bin/zsh
# round.sh [plan] [kit] [tex] [mats] [props]   rebuilds what is named, takes in all changes, starts the town. Meant for bg.py; ends its report with "ROUND OVER".
cd "$(dirname $0)/../.."; PY="Tools/.venv/bin/python -u"; L=Tools/world/look.sh; export WAIT=1200
zsh $L ed stop | head -1
[[ $* = *kit* ]] && ${=PY} Tools/world/kit_zb.py | head -1
[[ $* = *tex* ]] && ${=PY} Tools/world/gentex.py | cut -c1-40
[[ $* = *plan* ]] && ${=PY} Tools/world/plan.py | tail -1
[[ $* = *serres* ]] && ${=PY} Tools/world/plan_serres.py | tail -1
[[ $* = *port* ]] && ${=PY} Tools/world/plan_port.py | tail -1
r=$(zsh Tools/world/check.sh 8); echo $r; [[ $r = *error* ]] && { echo ROUND OVER; exit; }
zsh $L refresh; zsh $L ed open | head -1
[[ $* = *mats* ]] && zsh $L ed TownArt.Mats
[[ $* = *props* ]] && zsh $L ed TownArt.NewProps; [[ $* = *light* ]] && zsh $L ed TownArt.Lighten | cut -c1-3000
zsh $L start 600; uptime; echo ROUND OVER
