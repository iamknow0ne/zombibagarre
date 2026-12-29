#!/bin/zsh
# The bot sits on roof after roof for a whole wave in the built app: sit.sh town roofs wave [view] [pace]. Result in Captures/sit_<town>.txt, log Logs/app_sit_<town>.log
cd "$(dirname "$0")/.."; setopt nonomatch; B="$HOME/Library/Application Support/iamknow0ne/Zombie Bagarre/bot"; L="$PWD/Logs/app_sit_$1.log"; mkdir -p "$B"; rm -f "$B/bot.txt" "$B"/shot*
open -g -n "Builds/${APP:-Mac}/Zombie Bagarre.app" --args -screen-fullscreen 0 -screen-width 960 -screen-height 540 -logFile "$L" -zbhook -zbbot ${4:-top} carbine 0.7 5000 ${5:-2} 99 $1
for i in {1..90}; do sleep 2; [[ $(zsh Tools/ask.sh state) == *"play wave"* ]] && break; done; sleep 3; zsh Tools/ask.sh "sit $2 $3"
for i in {1..700}; do sleep 5; r=$(zsh Tools/ask.sh report); print -r -- "$r" > Captures/sit_$1_$3.txt; [[ $r == done* ]] && break; done
P=$(ps axo pid,command | grep "app_sit_$1.log" | grep "Contents/MacOS" | grep -v grep | awk '{print $1}'); [[ -n $P ]] && kill $P; cat Captures/sit_$1_$3.txt; grep -aE "Exception" -A2 "$L" | sort | uniq -c | sort -nr | head -6
