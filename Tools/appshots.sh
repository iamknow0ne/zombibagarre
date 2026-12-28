#!/bin/zsh
# Stills of the running app's own window every n seconds: appshots.sh count seconds
cd "$(dirname "$0")/.."; for i in {1..$1}; do sleep $2; W=$(/tmp/zbwinid | head -1); [[ -z $W ]] && exit; screencapture -x -o -l${W%% *} /tmp/zbt.png && sips -Z 1600 -s format jpeg /tmp/zbt.png --out Captures/app/n$i.jpg >/dev/null; [[ $i == 2 ]] && zsh Tools/ask.sh god > /dev/null; done
