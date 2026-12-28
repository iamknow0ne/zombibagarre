#!/bin/zsh
# One page or moment in several sizes: look.sh name  -> Captures/more/name_{desk,tall,wide}.jpg
G=$(dirname $0)/gd.sh; cd "$(dirname "$0")/../../../.."; mkdir -p Captures/more
for s in desk:1600:900:1 tall:420:685:2 wide:912:330:1.6; do p=(${(s/:/)s}); rm -f Captures/more/$1_$p[1].jpg; $G "Ui.UiDev.Sized Captures/more/$1_$p[1].jpg $p[2] $p[3] $p[4]" >/dev/null; for i in {1..40}; do [[ -s Captures/more/$1_$p[1].jpg ]] && break; sleep .2; done; sleep .3; done
