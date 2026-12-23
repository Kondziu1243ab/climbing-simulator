#!/usr/bin/env bash
# Runs a script in Play Mode of the main scene and cleans up after it: play.sh RecordRun [Method=Run] [seconds=110]
cd "$(dirname "$0")/../.." || exit 1
unity="${UNITY_CLI:-$LOCALAPPDATA/Unity/bin/unity.exe}"; dev=Tools/dev
"$unity" command editor.playmode start >/dev/null 2>&1; "$unity" status --until-ready --timeout 40 >/dev/null 2>&1
bash $dev/run.sh "$1" "${2:-Run}" "${3:-110}"
bash $dev/run.sh AfterPlay DeleteRecord 20
"$unity" command editor.playmode stop >/dev/null 2>&1; "$unity" status --until-ready --timeout 40 >/dev/null 2>&1
bash $dev/run.sh AfterPlay RestoreSettings 20
bash $dev/run.sh ConsoleReport Run 20
git status --short -- ProjectSettings Assets | grep -E 'ProjectSettings|SDF' && echo "UWAGA: Unity dopisalo cos do plikow powyzej, nie commituj ich."
exit 0
