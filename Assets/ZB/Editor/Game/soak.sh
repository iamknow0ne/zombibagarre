#!/bin/zsh
# Plays many runs in a row and keeps the results in Captures/bot.jsonl. Each line below: view weapon skill difficulty(0..2).
cd "$(dirname "$0")/../../../.."; G=Assets/ZB/Editor/Game/gd.sh; $G GameDev.Fast >/dev/null; $G "Settings.Set sandbox 1" > /dev/null
while read v w s d; do [[ -z $v ]] && continue; $G "Settings.Set difficulty $d" >/dev/null; $G "Bot.Go $v $w $s ${PACE:-5} 1" >/dev/null
  for i in {1..150}; do sleep 2; [[ $($G "get Bot.on") == False ]] && break; done; $G GameDev.State | cut -c1-330; done <<< "$1"
$G "Settings.Set difficulty 1" >/dev/null; $G "Settings.Set sandbox 0" >/dev/null
