#!/bin/zsh
# Asks the built app something while it plays by itself (see BotAsk.cs): ask.sh info | frame | "wave 7" | "vol Fog 0" | "pic name"
D="$HOME/Library/Application Support/iamknow0ne/Zombie Bagarre/bot"; rm -f "$D/out.txt"; echo "$*" > "$D/in.tmp"; mv "$D/in.tmp" "$D/in.txt"; for i in {1..100}; do [[ -s "$D/out.txt" ]] && { cat "$D/out.txt"; echo; exit; }; sleep .1; done; echo "no answer"
