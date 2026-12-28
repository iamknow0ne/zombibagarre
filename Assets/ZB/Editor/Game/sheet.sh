#!/bin/zsh
# Several stills on one sheet, to judge a movement at a glance: sheet.sh out columns a.jpg b.jpg ...
out=$1; cols=$2; shift 2; cd "$(dirname "$0")/../../../../Captures"; t=$(mktemp -d); i=0
for f in "$@"; do cp $f $t/$(printf %03d $i).jpg; ((i++)); done
ffmpeg -loglevel error -y -framerate 1 -i $t/%03d.jpg -vf "scale=640:-2,tile=${cols}x$((($#+cols-1)/cols))" -frames:v 1 -update 1 $out.jpg; rm -r $t; ls $out.jpg
