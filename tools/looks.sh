#!/usr/bin/env bash
# Photographs all string endings of a class again and makes the sheets _work/shots/look-<class>-1..3.jpg: tools/looks.sh <class> [more options]
cd "$(dirname "$0")/.."; c=$1; shift; t=lk; rm -f _work/shots/$c-$t*-end-*.png; e(){ (LIMIT=75 LINES_MAX=90 tools/try.sh --try=ends --hero=$c --kind=16867 --near=7 --only=$1 --tag=$t --nohints "${@:2}" 2>&1 | grep -aE "WRONG|before the last|FAILED|xception|rror:" | sort -u | cut -c1-260 | head -6) & }
e LLL,LH,LLH "$@"; e LLLH,LLS "$@"; e MH,S,T,U,M "$@"; wait
mapfile -t all < <(ls _work/shots | sed -n "s/^$c-$t.*-end-\(.*\)-b\.png$/\1/p" | awk -F- 'BEGIN{split("LLL LH LLH LLLH LLS MH S T U M",o," ");for(i in o)r[o[i]]=i}{print r[$1]" "$0}' | sort -n | cut -d' ' -f2-)
n=$(( (${#all[@]} + 2) / 3 )); for i in 0 1 2; do python tools/ends.py $c $t look-$c-$((i+1)) "${all[@]:i*n:n}"; done
