#!/bin/zsh
# The new pages at three sizes -> Captures/more/*.jpg and more/pages.jpg
cd "$(dirname "$0")/../../../.."; G=Assets/ZB/Editor/Game/gd.sh; L=Assets/ZB/Editor/Game/look.sh
$G "GameDev.Start rook carbine top" >/dev/null; sleep 1; $G GameDev.God >/dev/null; $G GameDev.Quiet >/dev/null; $G "set Run.wave 3" >/dev/null; $G "set Run.lull 300" >/dev/null; $G "Progress.GainCoins 700" >/dev/null; sleep 1
for p in mara lenoir nocturne map outfit; do $G "Trials.Greet $p" >/dev/null; $G "Trials.Page $p" >/dev/null; sleep .4; zsh $L $p; $G "Trials.Page none" >/dev/null; done
