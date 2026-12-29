#!/bin/zsh
# Runs one of the coroutines in Trials and prints what it says: trial.sh "Edges -14 -16" [seconds]
G=$(dirname $0)/gd.sh; zsh $G "Trials.$1" >/dev/null; for i in {1..${2:-120}}; do sleep 1; [[ $(zsh $G "get Trials.running") == *False* ]] && break; done; echo "-- $1"; zsh $G "get Trials.report"
