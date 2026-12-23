#!/usr/bin/env bash
# Runs a script from Tools/dev/scripts in the open editor: run.sh VirtualPlayer [Method=Run] [seconds=100]
# After a change in Assets call recompile.sh first.
cd "$(dirname "$0")/../.." || exit 1
unity="${UNITY_CLI:-$LOCALAPPDATA/Unity/bin/unity.exe}"
"$unity" command script run --timeout "${3:-100}" --file "$(pwd -W)/Tools/dev/scripts/$1.cs" --entry "$1.${2:-Run}" 2>&1 </dev/null \
    | sed 's/\\n/\n/g' | grep -vE 'assemblyName|Ms:|diagnostics: \[\]|hint'
