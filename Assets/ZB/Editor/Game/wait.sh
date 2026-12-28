#!/bin/zsh
# Waits (at most $1 seconds) for bg.sh to finish, then shows what it said.
cd "$(dirname "$0")/../../../.."; for i in {1..${1:-90}}; do [[ -f Logs/bg.done ]] && break; sleep 1; done; [[ -f Logs/bg.done ]] || echo "still running"; tail -${2:-40} Logs/bg.txt | cut -c1-600
