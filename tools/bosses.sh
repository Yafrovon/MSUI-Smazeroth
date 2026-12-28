#!/usr/bin/env bash
# How long every boss lasts against every class, and what it does to the hero: tools/bosses.sh [seed] [classes…]. OPTS=--still for one who never moves. TOUGH= (empty) lets the hero die. BOSSES="ramparts:17308 …" for some only. Nazan needs `--try=stage`.
{
cd "$(dirname "$0")/.."; seed=${1:-1}; shift; cls=("$@"); [ $# -gt 0 ] || cls=(Warrior Paladin Shaman Mage Priest); n=0
for b in ${BOSSES:-ramparts:17306 ramparts:17308 bloodfurnace:17381 bloodfurnace:17380 bloodfurnace:17377}; do for c in "${cls[@]}"; do while [ $(jobs -rp | wc -l) -ge ${AT_ONCE:-9} ]; do sleep .5; done; (REALM=${b%:*} OPTS=${OPTS---lively} tools/duel.sh - $c ${b#*:} $seed | grep -aoE "\[boss\].*stood still [0-9]+ %|.*(xception|FAILED).*" | sed -E "s/^\[boss\] ([^:]*): /\1 | $c: /; s/ after/,/" | cut -c1-170) & done; done; wait
exit
}
