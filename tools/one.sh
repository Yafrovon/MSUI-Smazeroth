#!/usr/bin/env bash
# Tries single quests, up to four at a time: tools/one.sh <class> <quest number> [quest number ...]
cd "$(dirname "$0")/.." && cls=$1; shift; n=0; for q in "$@"; do (LIMIT=70 LINES_MAX=300 tools/try.sh --try=quests --hero=$cls --quest=$q --tag=one$q --noshots --speed=5 --time=24 2>&1 | grep -E "\[quests\] (done|TROUBLE)|\[quests\]   |FAILED|xception|   at Leg" | grep -E "\($q\)|$q|   |FAILED|xception" | tail -5 | cut -c1-330) & n=$((n+1)); [ $((n % 4)) = 0 ] && wait; done; wait
