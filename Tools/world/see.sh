#!/bin/zsh
# see.sh "kinds for round.sh, or -" "Eye place" "Top place" ...   rebuilds, waits for the town, then one sheet of stills: /tmp/zbw_sheet.jpg. Meant for bg.py; ends with "SEEN".
cd "$(dirname $0)/../.."; r=$1; shift; rm -f /tmp/zbp_seen; rm -f /tmp/zbw_sheet.jpg
[ "$r" = - ] || zsh Tools/world/round.sh ${=r} | cut -c1-260
WAIT=600 zsh Tools/world/sheet.sh "$@"; echo SEEN; touch /tmp/zbp_seen
