#!/bin/zsh
# hand_over.sh <main project> [go]   the files that git does not carry: lists what that project lacks, by folder; with "go" copies it. Nothing that is already there is touched.
cd "$(dirname $0)/../.."; T=${1:?which project}; [ -d "$T/Assets/ZB" ] || { echo "no such project: $T"; exit 1; }; n=-n; [ "$2" = go ] && n=
git ls-files -o -i --exclude-standard | grep "^Assets" | grep -v "DS_Store" | rsync -a ${n:+$n} --ignore-existing --itemize-changes --files-from=- ./ "$T/" | grep "^>f" | sed 's/^[^ ]* //' | awk -F/ '{f=$0; sub("/[^/]*$","",f); c[f]++} END {for (k in c) printf "%4d  %s\n", c[k], k}' | sort -k2
[ -n "$n" ] && echo "only listed: add \"go\" to copy" || echo copied
