#!/bin/zsh
# Builds go to Builds/New. When that app has shown that it starts and plays, this puts it where the player finds it.
cd "$(dirname "$0")/../Builds"; [[ -d "New/Zombie Bagarre.app" ]] || { echo nothing new; exit 1; }
ps axo command | grep -v grep | grep -q "$PWD/Mac/Zombie Bagarre.app" && { echo "somebody is playing: not now"; exit 1; }
rm -rf Mac/next.app; cp -Rc "New/Zombie Bagarre.app" Mac/next.app && { rm -rf Mac/before.app; [[ -d "Mac/Zombie Bagarre.app" ]] && mv "Mac/Zombie Bagarre.app" Mac/before.app; mv Mac/next.app "Mac/Zombie Bagarre.app"; cp New/build.txt Mac/build.txt; rm -rf Mac/before.app; ls -ld "Mac/Zombie Bagarre.app"; }
