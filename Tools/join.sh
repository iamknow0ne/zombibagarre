#!/bin/bash
# join.sh [World Cast Arms Game Face]: bring each builder's own folders into this project. Only copies what changed.
cd "$(dirname "$0")/.."; W=../ZombieBagarre-work
take() { # take <who> <path under the project>...
  local who=$1; shift
  for p in "$@"; do
    [ -e "$W/$who/$p" ] || { echo "missing $who/$p"; continue; }
    mkdir -p "$(dirname "$p")"
    if [ -d "$W/$who/$p" ]; then rsync -a --delete --exclude __pycache__ --exclude .DS_Store "$W/$who/$p/" "$p/"; else rsync -a "$W/$who/$p" "$p"; fi
    [ -e "$W/$who/$p.meta" ] && rsync -a "$W/$who/$p.meta" "$p.meta"
  done
}
for who in ${@:-World Cast Arms Game Face}; do
  case $who in
    World) take World Assets/ZB/{Scripts,Editor,Shaders,Resources,Art}/World Assets/ZB/Resources/Sh/TownRain.shader Assets/ZB/Resources/Sh/TownFlame.shader Assets/StreamingAssets/Town Tools/world docs/JOIN-World.md;;
    Cast) take Cast Assets/ZB/{Scripts,Editor,Shaders,Resources}/Cast Tools/Cast docs/JOIN-Cast.md;;
    Arms) take Arms Assets/ZB/{Scripts,Editor,Resources,Art}/Arms Assets/ZB/{Scripts,Shaders,Resources,Art}/Fx docs/JOIN-Arms.md;;
    Game) take Game Assets/ZB/{Scripts,Editor,Resources}/Game docs/JOIN-Game.md;;
    Face) take Face Assets/ZB/{Scripts,Editor,Resources}/{Ui,Audio} docs/JOIN-Face.md;;
  esac
  echo "$who joined"
done
