#!/bin/zsh
# A bot night in a big window, a picture every few seconds: album.sh town [view] [every] -> Captures/album/NNN.jpg and thumbs.jpg (numbers: row by row, twelve in a row)
cd "$(dirname "$0")/.."; setopt nonomatch; rm -rf Captures/album; mkdir -p Captures/album; L="$PWD/Logs/album.log"
open -g -n "Builds/Trial/Zombie Bagarre.app" --args -screen-fullscreen 0 -screen-width 1600 -screen-height 900 -logFile "$L" -zbbot ${2:-both} carbine 0.8 1500 1.6 1 $1; sleep 6; n=0
while true; do P=$(ps axo pid,command | grep "Logs/album.log" | grep "Contents/MacOS" | grep -v grep | awk '{print $1}'); [[ -z $P ]] && break; w=$(/tmp/zbwinid | head -1 | awk '{print $1}'); [[ -n $w ]] && { n=$((n+1)); screencapture -x -o -t jpg -l "$w" Captures/album/$(printf %03d $n).jpg; }; sleep ${3:-4}; done
cd Captures/album; ffmpeg -loglevel error -y -start_number 1 -i %03d.jpg -vf "scale=200:-2,tile=12x12" -q:v 4 -frames:v 2 thumbs%d.jpg; ls | wc -l; echo fin
