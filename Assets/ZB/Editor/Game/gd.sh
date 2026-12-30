#!/bin/zsh
# Quick questions to this project's editor (see Remote.cs).
#   gd.sh 'GameDev.State'          one command, prints the answer
#   gd.sh build                    take in changed files, compile, print errors
#   gd.sh run                      enter play and wait until the menu is there
#   gd.sh shot name                still from the main camera into Captures
cd "$(dirname "$0")/../../../.."
say() { rm -f Temp/gd.out; echo "$1" > Temp/gd.tmp; mv Temp/gd.tmp Temp/gd.in; for i in {1..${2:-300}}; do [[ -f Temp/gd.out ]] && { cat Temp/gd.out; echo; return 0; }; sleep .1; done; echo "no answer"; rm -f Temp/gd.in; return 1; }
case $1 in
  build) say stop > /dev/null; for i in {1..60}; do sleep 1; [[ $(say status 20) == *"playing False"* ]] && break; done; sleep 1; n=$(wc -c < Logs/zb_editor.log | tr -d ' '); say refresh 900 > /dev/null; sleep 2
    for i in {1..100}; do s=$(say status 20); [[ $s == *"compiling False"* ]] && break; sleep 1; done; echo $s; tail -c +$n Logs/zb_editor.log | grep -E "error CS|Shader error" | sort -u | cut -c1-240 | head -${2:-25} ;;
  run) say stop > /dev/null; sleep 1; say play > /dev/null; for i in {1..240}; do sleep 1; s=$(say "get Run.phase" 30); [[ $s == menu ]] && break; done; echo $s ;;
  shot) rm -f Captures/$2.jpg; say "shot $2"; for i in {1..100}; do [[ -s Captures/$2.jpg ]] && break; sleep .2; done; ls -la Captures/$2.jpg | cut -c20-90 ;;
  frame) mkdir -p Captures/join; rm -f Captures/join/$2.jpg; say "Ui.UiDev.Frame Captures/join/$2.jpg" > /dev/null; for i in {1..60}; do [[ -s Captures/join/$2.jpg ]] && break; sleep .3; done; ls Captures/join/$2.jpg ;;   # the game with its interface
  *) say "$1" ${2:-300} ;;
esac
