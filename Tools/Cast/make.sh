#!/bin/zsh
# everything from bodies to painted sheets; the editor then runs CastImport.Looks and CastImport.Sheets <set>
cd "$(dirname $0)/../.."; P=Tools/out/venv/bin/python
for h in ${=HEROES:-torque warden dredger bloom rook saint vesper}; do $P -u Tools/Cast/build.py $h; $P -u Tools/Cast/tex.py $h; done
