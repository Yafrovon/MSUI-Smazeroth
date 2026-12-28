#!/usr/bin/env bash
# Pictures of string endings in the open, several at the same time: tools/ends.sh <class> <tag> <paths…>. Then a sheet with six moments each: _work/shots/<class>-<tag>.jpg. KIND: whom to strike.
cd "$(dirname "$0")/.."; c=$1; t=$2; shift 2; rm -f _work/shots/$c-$t*-end-*.png; for p in "$@"; do (LIMIT=${LIMIT:-60} LINES_MAX=400 tools/try.sh --try=ends --hero=$c --level=62 --nohints --long --only=$p --kind=${KIND:-16879} --tag=$t$p 2>&1 | grep -aE "WRONG|rror" | head -5 | cut -c1-200) & done; wait; python tools/ends6.py $c $t
