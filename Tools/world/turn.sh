#!/bin/zsh
# turn.sh "kinds for round.sh" "Eye place" ...   waits until nobody has this folder's editor, opens it, looks (see.sh), closes it again. Meant for bg.py; ends with "TURN OVER".
cd "$(dirname $0)/../.."; L=Tools/world/look.sh; busy() { kill -0 $(cat Logs/zb_editor.pid 2>/dev/null) 2>/dev/null || [ -n "$(pgrep -f "projectPath $PWD( |$)")" ]; }
rm -f /tmp/zbp_seen; while busy; do sleep 4; done; echo "my turn $(date +%H:%M:%S)"
for i in 1 2 3; do r=$(zsh Tools/world/check.sh 3); [[ $r = *error* ]] || break; echo $r; sleep 25; done; [[ $r = *error* ]] && { echo "TURN OVER, scripts do not compile"; exit; }
t0=$(date +%s); zsh $L up | tail -3; mine=$(cat Logs/zb_editor.pid); [ $(stat -f%m Logs/zb_editor.pid) -ge $t0 ] || { echo "TURN OVER, somebody else opened it"; exit; }
echo "${WHO:-world} $mine" > Logs/zb_editor.owner   # whoever starts the editor signs for it; nobody sends orders to an editor signed by another, and one without a signature is left alone
 r=$1; shift; zsh Tools/world/see.sh "$r" "$@"
[ "${KEEP:-0}" = 1 ] && { echo "kept open"; exit; }
[ "$(cat Logs/zb_editor.owner)" = "${WHO:-world} $mine" ] && python3 Tools/zb.py down && rm -f Logs/zb_editor.owner; echo "TURN OVER $(date +%H:%M:%S)"
