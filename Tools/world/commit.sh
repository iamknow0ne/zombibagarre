#!/bin/zsh
# commit.sh "message"   commits the World's own files only: someone else may be at work in the same folder.
cd "$(dirname $0)/../.."; git add Assets/ZB/Scripts/World Assets/ZB/Editor/World Assets/ZB/Shaders/World Assets/ZB/Resources/World Assets/ZB/Resources/Sh Tools/world docs/JOIN-Serres.md 2>/dev/null; git commit -qm "$1" -- Assets/ZB/Scripts/World Assets/ZB/Editor/World Assets/ZB/Shaders/World Assets/ZB/Resources/World Assets/ZB/Resources/Sh Tools/world $(ls docs/JOIN-Serres.md 2>/dev/null); git log --oneline | head -1
