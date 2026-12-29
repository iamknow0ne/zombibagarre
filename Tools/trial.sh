#!/bin/zsh
# Tests never run in the player's app: this makes a twin of Builds/New with its own identity and shader cache; bot and trials keep their saves in the bot folder in Builds/Trial. trial.sh [cold]: also empties its shader cache, as on a Mac that never ran the game
cd "$(dirname "$0")/.."; setopt nonomatch; I=games.zombibagarre.saintroch.trial; C="$(getconf DARWIN_USER_CACHE_DIR)$I"
if [[ $1 != cold || ! -d Builds/Trial ]]; then rm -rf Builds/Trial; mkdir -p Builds/Trial; A="Builds/Trial/Zombie Bagarre.app"; cp -Rc "Builds/New/Zombie Bagarre.app" "$A"; plutil -replace CFBundleIdentifier -string $I "$A/Contents/Info.plist"; codesign --force --sign - "$A" 2>&1 | tail -1; fi
[[ $1 == cold ]] && { rm -rf "$C"; echo cold; }; du -sh "$C" 2>/dev/null
