#!/bin/zsh
# Whole nights played by the built Mac app, from wave 1 to extraction, hero mortal: nights.sh town view pace nights seconds [weapon]. One line a night in Captures/nights.jsonl; log: Logs/app_<town>_<view>.log
cd "$(dirname "$0")/.."; setopt nonomatch; B="$HOME/Library/Application Support/iamknow0ne/Zombie Bagarre/bot"; L="$PWD/Logs/app_$1_$2.log"; mkdir -p "$B"; rm -f "$B"/bot.jsonl "$B/bot.txt" "$B"/shot*
open ${=OPEN:--g} -n -W "Builds/Trial/Zombie Bagarre.app" --args -screen-fullscreen 0 -screen-width 960 -screen-height 540 -logFile "$L" -zbbot $2 ${6:-carbine} ${SKILL:-0.7} ${5:-1500} ${3:-2} ${4:-1} $1 ${=EXTRA}
[[ -f "$B/bot.jsonl" ]] && sed "s/^{/{\"town\":\"$1\",/" "$B/bot.jsonl" | tee -a Captures/nights.jsonl; cat "$B/bot.txt"; grep -aE "Exception|HITCH" "$L" | sort | uniq -c | head -20
