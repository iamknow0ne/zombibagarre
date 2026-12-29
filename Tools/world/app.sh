#!/bin/zsh
# app.sh build [dev]              builds this workshop's own Mac app (its own name and saves). Waits for the build lock and for the editor; meant for bg.py. Ends with "BUILT" or "NOT BUILT"
#                                 dev: the development build that can record pipelines (Warmth.cs), in Builds/Dev; DEV=1 before open, do and quit speaks to that one
# app.sh open [town] [args]       starts it in a window in the background and waits for the menu. The bot is on and idle: nothing touches the player's saves
# app.sh do 'line' 'line'         orders for the running app, as look.sh do (WorldRemote.cs); "shot name" lands in Captures/app/name.jpg
# app.sh quit                     stops the app this script started, and only that one
cd "$(dirname $0)/../.."; N="Zombie Bagarre Atelier"; B="$HOME/Library/Application Support/iamknow0ne/$N/bot"; [ "$1 $2" = "build dev" ] && DEV=1; [ "${DEV:-0}" = 1 ] && K=Dev || K=Mac; A="$PWD/Builds/$K/Zombie Bagarre.app"; LOCK=/tmp/zb/build.lock; LOG="$PWD/Logs/app_atelier.log"
send() { rm -f "$B/world_out.txt"; printf '%s\n' "$@" > "$B/world_in.part"; mv "$B/world_in.part" "$B/world_in.txt"; for i in $(seq 1 ${WAIT:-400}); do [ -f "$B/world_out.txt" ] && { grep -v '^done' "$B/world_out.txt"; return; }; sleep .25; done; echo "no answer"; }
mine() { ps axo pid,command | grep -F "$A/Contents/MacOS" | grep -v grep | awk '{print $1}'; }
busy() { kill -0 $(cat Logs/zb_editor.pid 2>/dev/null) 2>/dev/null; }
case $1 in
 build) while true; do busy && { sleep 4; continue; }; mkdir $LOCK 2>/dev/null || { sleep 4; continue; }; busy || break; rmdir $LOCK; done; trap "rmdir $LOCK 2>/dev/null" EXIT INT TERM      # both must be free, and neither is kept waiting for the other
  echo "building $(date +%T)"; rm -f Builds/$K/build.txt; /Applications/Unity/Hub/Editor/6000.5.1f1/Unity.app/Contents/MacOS/Unity -batchmode -quit -projectPath "$PWD" -executeMethod ZB.Ed.WorldApp.$([ $K = Dev ] && echo Dev || echo Build) -logFile "$PWD/Logs/app_build.log" & p=$!; echo -n $p > Logs/zb_editor.pid; echo "world $p" > Logs/zb_editor.owner; wait $p; rm -f Logs/zb_editor.owner
  cat Builds/$K/build.txt 2>/dev/null; grep -E "error CS|Shader error|Error building" Logs/app_build.log | sort -u | head -5; grep -q Succeeded Builds/$K/build.txt 2>/dev/null && echo "BUILT $(date +%T)" || echo "NOT BUILT $(date +%T)";;
 open) t=${2:-les-serres}; [ $# -gt 1 ] && shift 2 || shift; [ -n "$(mine)" ] && { echo "already open"; exit; }; mkdir -p "$B" Captures/app; rm -f "$B"/world_*.txt(N) "$B/bot.jsonl"; open -g -n "$A" --args -screen-fullscreen 0 -screen-width ${W:-1600} -screen-height ${H:-900} -logFile "$LOG" -zbserres -zbbot top carbine 0.8 100000 1 0 $t "$@"
  for i in $(seq 1 60); do sleep 1; r=$(WAIT=12 send "GameDev.State"); [[ $r == *"-> menu"* ]] && break; done; echo "$r" | cut -c1-120;;
 do) shift; send "$@"; for l in "$@"; do [[ $l == shot\ * ]] && { n=${l#shot }; [ -f "$B/$n.jpg" ] && mkdir -p Captures/app && cp "$B/$n.jpg" "Captures/app/$n.jpg"; }; done;;
 quit) for p in $(mine); do kill $p; done; echo stopped;;
esac
