#!/usr/bin/env bash
# Recompiles the open Unity project, waits for it and shows the errors.
cd "$(dirname "$0")/../.." || exit 1
unity="${UNITY_CLI:-$LOCALAPPDATA/Unity/bin/unity.exe}"
"$unity" command script recompile >/dev/null 2>&1
sleep 1
for _ in $(seq 60); do
    state=$("$unity" command script recompile_status 2>&1)
    echo "$state" | grep -qE 'status: (completed|up_to_date|failed)' && break
    sleep 1
done
errors=$(echo "$state" | grep -E 'error CS[0-9]' | sed 's/", "/\n/g')
if [ -n "$errors" ]; then echo "$errors" | cut -c1-300 | head -20; exit 1; fi
"$unity" status --until-ready --timeout 60 >/dev/null 2>&1
