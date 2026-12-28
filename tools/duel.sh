#!/usr/bin/env bash
# One boss alone, several times side by side: tools/duel.sh <snapshot or -> <class> <kind> <seeds…>. REALM is the dungeon, OPTS more options, such as --still (never moves) or --lively (never stands). TOUGH= (empty) lets the hero die.
{
root="$(cd "$(dirname "$0")/.." && pwd)"; godot="${GODOT:-godot}"
snap=$1; cls=$2; kind=$3; shift 3; p="$root/godot"; [ "$snap" = - ] || p="$root/_work/snap/$snap/godot"; export LEGENDS_WORK="$(cygpath -m "$root")/_work/"; tough=${TOUGH---tough}
for s in "$@"; do (log="$root/_work/logs/duel-$snap-$cls-$kind-$s$OPTS$tough.log"; timeout ${LIMIT:-130} "$godot" --path "$(cygpath -m "$p")" --position -4000,-4000 --resolution 640x360 --disable-vsync --max-fps 160 -- --try=boss --realm=${REALM:-ramparts} --kind=$kind --hero=$cls --level=${LEVEL:-61} --seed=$s --speed=4 --time=360 $tough --nohints --noshots --tag=du-$snap-$s $OPTS 2>&1 | head -300 > "$log"; grep -aE "\[boss\]|xception|FAILED" "$log" | sed "s/^/$snap $cls $OPTS seed $s: /" | cut -c1-420) & done; wait
exit
}
