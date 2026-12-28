#!/bin/zsh
# MakeHuman community packs into Tools/dl/mh. mh_list.py then keeps only the items marked CC0.
cd "$(dirname $0)/../dl/mh" || exit 1
B=https://static.makehumancommunity.org/assets/assetpacks
mkdir -p html zip x
for p in makehuman_system_assets shirts01 shirts02 shirts03 pants01 pants02 pants03 suits01 suits02 suits03 dress01 dress02 dress03 skirts01 skirts02 hats01 hats02 hats03 hats04 hair01 hair02 hair03 shoes01 shoes02 shoes03 gloves01 masks01 masks02 equipment01 equipment02 equipment03 skins01 skins02 skins03 glasses01 eyebrows01; do
  curl -s $B/$p.html -o html/$p.html
  for u in $(grep -oE 'https?://files[^"]*\.zip' html/$p.html | sort -u); do
    f=zip/$(basename $u); [ -s $f ] || curl -sL --retry 3 $u -o $f
    [ -d x/$(basename $f .zip) ] || unzip -qo $f -d x/$(basename $f .zip)
  done
  echo "$p done"
done
# morph targets, base mesh and rig from the program's own repository (CC0 data)
[ -d makehuman ] || git clone -q --depth 1 https://github.com/makehumancommunity/makehuman.git
echo ALLDONE
