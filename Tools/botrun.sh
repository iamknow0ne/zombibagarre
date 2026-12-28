#!/bin/zsh
# Lets the built Mac app play by itself in a window that stays in the background: botrun.sh view weapon skill seconds. (Without a window a built game draws no world.) Log: Logs/app_<view>.log, stills: Captures/app.
cd "$(dirname "$0")/.."; B="$HOME/Library/Application Support/iamknow0ne/Zombie Bagarre/bot"; rm -f "$B"/shot* "$B/bot.txt"; mkdir -p Captures/app
open -g -n -W "Builds/Mac/Zombie Bagarre.app" --args -screen-fullscreen 0 -screen-width 1600 -screen-height 900 -logFile "$PWD/Logs/app_${1:-top}.log" -zbbot ${1:-top} ${2:-carbine} ${3:-0.7} ${4:-60}
cat "$B/bot.txt"; for f in "$B"/shot*.png; do sips -s format jpeg "$f" --out "Captures/app/${1:-top}_${${f:t}:r}.jpg" >/dev/null; done; grep -E "Exception|rror:|null Unity" "Logs/app_${1:-top}.log" | sort | uniq -c | head
