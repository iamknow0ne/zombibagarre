#!/bin/zsh
# Travels to a town and waits until the hero stands there: town.sh id
G=$(dirname $0)/gd.sh; $G "GameDev.Go $1" ; for i in {1..240}; do sleep 1; [[ $($G "get Run.phase") == play && $($G "get Town.I.id") == $1 ]] && break; done; $G "get Town.I.id"; $G GameDev.Memory
