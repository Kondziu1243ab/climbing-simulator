#!/usr/bin/env bash
# Runs a script in Play Mode of the main scene and cleans up after it: play.sh RecordRun [Method=Run] [seconds=110]
# The methods Lab, Puzzles, Falls, Bodies, Ropes, Jumps and Technique run in the scene with one board for every hold, Trial, Rescue and TiredHand on the wall for fatigue and falls, Sprint on the fast test wall.
cd "$(dirname "$0")/../.." || exit 1
unity="${UNITY_CLI:-$LOCALAPPDATA/Unity/bin/unity.exe}"; dev=Tools/dev
{ [ "$2" = Lab ] || [ "$2" = Puzzles ] || [ "$2" = Falls ] || [ "$2" = Jumps ] || [ "$2" = Bodies ] || [ "$2" = Ropes ] || [ "$2" = Technique ]; } && bash $dev/run.sh Scenes OpenLab 30
{ [ "$2" = Trial ] || [ "$2" = Rescue ] || [ "$2" = TiredHand ]; } && bash $dev/run.sh Scenes OpenTrial 30
[ "$2" = Sprint ] && bash $dev/run.sh Scenes OpenSprint 30
"$unity" command editor.playmode start >/dev/null 2>&1; "$unity" status --until-ready --timeout 40 >/dev/null 2>&1
bash $dev/run.sh "$1" "${2:-Run}" "${3:-110}"
bash $dev/run.sh AfterPlay DeleteRecord 20
"$unity" command editor.playmode stop >/dev/null 2>&1; "$unity" status --until-ready --timeout 40 >/dev/null 2>&1
bash $dev/run.sh AfterPlay RestoreSettings 20
bash $dev/run.sh ConsoleReport Run 20
{ [ "$2" = Lab ] || [ "$2" = Puzzles ] || [ "$2" = Falls ] || [ "$2" = Jumps ] || [ "$2" = Bodies ] || [ "$2" = Ropes ] || [ "$2" = Technique ] || [ "$2" = Trial ] || [ "$2" = Rescue ] || [ "$2" = TiredHand ] || [ "$2" = Sprint ]; } && bash $dev/run.sh Scenes OpenWall 30
git status --short -- ProjectSettings Assets | grep -E 'ProjectSettings|SDF' && echo "UWAGA: Unity dopisalo cos do plikow powyzej, nie commituj ich."
exit 0
