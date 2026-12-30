#!/bin/zsh
# Keeps the trial app (never the player's: it goes by its identity) out of sight while a round is running
cd "$(dirname "$0")/.."; while [[ ! -f Logs/bg.done ]]; do osascript -e 'tell application "System Events" to repeat with p in (every process whose bundle identifier is "games.zombibagarre.saintroch.trial")' -e 'if visible of p then set visible of p to false' -e 'end repeat' >/dev/null 2>&1; sleep 1; done
