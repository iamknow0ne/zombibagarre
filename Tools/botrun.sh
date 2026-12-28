#!/bin/zsh
# Lets the built Mac app play by itself without a window: botrun.sh view weapon skill seconds. Log in Logs/app_<view>.log, result and stills in the app's own "bot" save folder.
cd "$(dirname "$0")/.."; "Builds/Mac/Zombie Bagarre.app/Contents/MacOS/Zombie Bagarre" -batchmode -logFile "$PWD/Logs/app_${1:-top}.log" -zbbot ${1:-top} ${2:-carbine} ${3:-0.7} ${4:-60} >/dev/null 2>&1; echo "exit $?"
B="$HOME/Library/Application Support/iamknow0ne/Zombie Bagarre/bot"; cat "$B/bot.txt"; mkdir -p Captures/app; for f in "$B"/shot*.jpg; do cp "$f" "Captures/app/${1:-top}_${f:t}"; done; rm -f "$B"/shot*.jpg
grep -E "Exception|rror:|null Unity" "Logs/app_${1:-top}.log" | sort | uniq -c | head
