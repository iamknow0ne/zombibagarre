#!/bin/zsh
# The built app (Builds/Mac, made by ZB.Ed.DriveBuild.Mac) drives by itself in a window behind the others and writes down how it went:
#   testdrive.sh "lap saint-roch top saloon 45;circle saint-roch 3;boss port-des-cendres lorry"
# Results: ~/Library/Application Support/games.zombibagarre.saintroch.testdrive/bot/trials.txt, log Logs/testdrive.log. It quits at the end. See Scripts/Drive/DriveTrials.cs.
cd "$(dirname "$0")/.."; mkdir -p Logs
open -g -n "Builds/${APP:-Mac}/Zombie Bagarre.app" --args -screen-fullscreen 0 -screen-width ${2:-1920} -screen-height ${3:-1080} -logFile "$PWD/Logs/testdrive.log" -zbdrive -zbtrial "$1"
