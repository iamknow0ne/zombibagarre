#!/bin/zsh
# Puts the hero somewhere, waits, takes a still: spot.sh name x z view [yaw]
G=$(dirname $0)/gd.sh; $G "GameDev.At $2 $3 ${5:-0}" >/dev/null; $G "GameDev.View $4" >/dev/null; sleep ${6:-1.6}; $G frame $1
