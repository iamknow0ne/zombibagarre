#!/bin/zsh
# Nights one after the other in the trial app, each summed up in a few lines: round.sh "town view seconds [cold|-] [level skill]" (with a level: a player who starts from nothing; no window) ... -> Captures/round.txt
cd "$(dirname "$0")/.."; setopt nonomatch; : > Captures/round.txt
for r in "$@"; do a=(${=r}); [[ $a[4] == cold ]] && zsh Tools/trial.sh cold >/dev/null; SKILL=${a[6]:-0.7} EXTRA="${WINDOW:--batchmode} $MORE ${a[5]:+-zbfresh -zblevel $a[5]}" zsh Tools/nights.sh $a[1] $a[2] ${PACE:-2} 1 $a[3] > Logs/night.txt 2>&1; L=Logs/app_$a[1]_$a[2].log
{ echo "== $r  $(date +%H:%M)"; grep "^{" Logs/night.txt | cut -c1-420; grep "^frames\|problems" Logs/night.txt | cut -c1-260; grep -a "WARMTH" $L | tail -2 | cut -c1-200; echo "exceptions $(grep -ac Exception $L), over a tenth $(grep -ac HITCH $L), the worst:"; grep -a HITCH $L | sort -t' ' -k2 -nr | head -4 | cut -c1-170; grep -a BLOOM $L | cut -c1-600; } >> Captures/round.txt; done
