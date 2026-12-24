#!/usr/bin/env bash
# Tests in three phases (docs/development/physics/jak-testowac.md). The Unity editor must be open, outside of Play Mode.
#   test.sh                 phase 1: Solver and Body, after every change
#   test.sh Holds [Wall…]   phase 2: the group of the topic
#   test.sh all             phase 3: everything and the four Python models, before a commit
cd "$(dirname "$0")/../.." || exit 1
here=Tools/dev; out=Temp/dev-tests; mkdir -p "$out"
unity="${UNITY_CLI:-$LOCALAPPDATA/Unity/bin/unity.exe}"
bash "$here/recompile.sh" || exit 1

run() { # name, filter type, filter
    "$unity" command test run --mode editor --filter-type "$2" --filter "$3" --format json > "$out/$1.txt" 2>&1
    python "$here/test_report.py" "$out/$1.txt" "$1" </dev/null
}

if [ "$1" = all ]; then
    # The models run next to the tests with a low priority: no test measures time, and most of them use one core.
    failed=0
    pids=()
    for model in effort_solver fatigue_model test_boards jump_model; do
        nice -n 10 python "docs/analiza/modele/$model.py" > "$out/$model.txt" 2>&1 </dev/null & pids+=("$!:$model")
    done
    run all assembly ClimbingSim.Core.Tests || failed=1
    for pair in "${pids[@]}"; do
        if wait "${pair%%:*}"; then echo "${pair##*:}: OK"; else echo "${pair##*:}: ZLE, patrz $out/${pair##*:}.txt"; failed=1; fi
    done
    exit $failed
fi
failed=0
for group in "${@:-Solver}" ; do run "$group" category "$group" || failed=1; done
[ $# -eq 0 ] && { run Body category Body || failed=1; }
exit $failed
