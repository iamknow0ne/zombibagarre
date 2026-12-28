#!/bin/zsh
# look.sh up                 start the editor (zb.py down closes it)
# look.sh start              take in changed files, play, build the town, wait for it
# look.sh ed 'order'         an order for the editor (see WorldBridge.cs): refresh, play, stop, TownArt.Mats
# look.sh do 'line' 'line'   orders for the running town (see WorldRemote.cs), prints the answers
# look.sh name 'line' ...    the same, then a still: Captures/name.jpg and a smaller /tmp/zbw_name.jpg
# look.sh tour top|eye spot spot ...   several stills on one sheet: /tmp/zbw_tour.jpg
cd "$(dirname $0)/../.."; I=Temp/world_in.txt; O=Temp/world_out.txt; EI=Temp/world_ed.txt; EO=Temp/world_ed_out.txt; LOG=Logs/zb_editor.log
send() { rm -f $O; printf '%s\n' "$@" > $I.part; mv $I.part $I; for i in $(seq 1 ${WAIT:-170}); do [ -f $O ] && { grep -v '^done' $O; return; }; sleep .5; done; echo "no answer"; tail -2 $LOG | cut -c1-200; }
ed() { rm -f $EO; echo "$1" > $EI.part; mv $EI.part $EI; for i in $(seq 1 ${WAIT:-170}); do [ -f $EO ] && { cat $EO; return; }; sleep .5; done; echo "no answer from the editor"; }
bad() { tail -c +$1 $LOG | grep -E "Exception|error CS|Shader error|town: |TOWN |COST|Shader Graph at" | sort | uniq -c | sort -rn | head -${2:-12} | cut -c1-260; }
rm -f /tmp/zbw_tour.jpg /tmp/zbw_$1.jpg
case $1 in
 up) kill -0 $(cat Logs/zb_editor.pid 2>/dev/null) 2>/dev/null && { echo already up; exit; }; rm -f Temp/UnityLockfile $EI; rm -f $EO; echo -n $(python3 Tools/world/bg.py /dev/null /Applications/Unity/Hub/Editor/6000.5.1f1/Unity.app/Contents/MacOS/Unity -batchmode -projectPath $PWD -logFile $PWD/$LOG) > Logs/zb_editor.pid; for k in 1 2 3 4 5 6 7 8; do sleep 8; WAIT=12 r=$(ed open); [ "$r" = open ] && break; done; echo $r; bad 0;;
 ed) shift; n=$(stat -f%z $LOG); ed "$1"; bad $n;;
 refresh) n=$(stat -f%z $LOG); ed stop; sleep 1; ed refresh; sleep 2; ed state; bad $n;;
 start) n=$(stat -f%z $LOG); ed play; sleep 3; send "Boot ${TOWN:-port-des-cendres}"; for i in $(seq 1 ${2:-40}); do sleep 1; r=$(send State); case $r in *"ready "*) break;; esac; done; echo $r; bad $n;;
 do) shift; n=$(stat -f%z $LOG); send "$@"; bad $n;;
 tour) k=$2; shift 2; f=(); L=(); for s in $@; do [ $k = top ] && c=Top || c=Eye; L+=("$c $s" "wait ${T:-1.2}" "shot t_${k}_$s"); f+=(Captures/t_${k}_$s.jpg); done; send $L | grep ERR; Tools/.venv/bin/python - $f <<'E'
import sys; from PIL import Image; fs=sys.argv[1:]; w,h=960,540; c=2; im=Image.new('RGB',(w*c,h*((len(fs)+c-1)//c)))
for i,f in enumerate(fs): im.paste(Image.open(f).resize((w,h),Image.LANCZOS),((i%c)*w,(i//c)*h))
im.save('/tmp/zbw_tour.jpg',quality=86)
E
 ;;
 *) f=$1; shift; n=$(stat -f%z $LOG); send "$@" "wait ${T:-1.5}" "shot $f"; bad $n; sips -Z 1440 Captures/$f.jpg --out /tmp/zbw_$f.jpg >/dev/null;;
esac
