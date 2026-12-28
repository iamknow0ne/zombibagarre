#!/bin/zsh
# sheet.sh "Free x y z pitch yaw fov" "Eye place" ...   one still per order, all on one sheet: /tmp/zbw_sheet.jpg
cd "$(dirname $0)/../.."; L=(); f=(); i=0; rm -f /tmp/zbw_sheet.jpg
for s in "$@"; do case $s in *=*|Hour*|Weather*|Blast*|Fall*|wait*|Walk*|Drown*|Crowd*|WorldDev.*) L+=("$s"); continue;; esac; i=$((i+1)); L+=("$s" "wait ${T:-1.2}" "shot s_$i"); f+=(Captures/s_$i.jpg); done
zsh Tools/world/look.sh do $L | grep -E "ERR|answer|no such|xception"; Tools/.venv/bin/python - $f <<'E'
import sys; from PIL import Image; fs=sys.argv[1:]; w,h=960,540; c=2; im=Image.new('RGB',(w*c,h*((len(fs)+c-1)//c)))
for i,f in enumerate(fs): im.paste(Image.open(f).resize((w,h),Image.LANCZOS),((i%c)*w,(i//c)*h))
im.save('/tmp/zbw_sheet.part.jpg',quality=86)
E
mv /tmp/zbw_sheet.part.jpg /tmp/zbw_sheet.jpg
