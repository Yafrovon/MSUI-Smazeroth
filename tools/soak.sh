#!/usr/bin/env bash
# Plays the quests, or with WHAT=crawl a dungeon, with a copy of the game, so that work on the game can go on. Usage: tools/soak.sh <copy name> <seconds> <class> [more options]. Goes on where the last run of the same tag stopped with --saved.
root="$(cd "$(dirname "$0")/.." && pwd)"; godot="${GODOT:-godot}"
snap="$root/_work/snap/$1"; time="$2"; cls="$3"; shift 3; mkdir -p "$snap" "$root/_work/logs"; [ -d "$snap/godot" ] || cp -r "$root/godot" "$snap/godot"; export LEGENDS_WORK="$(cygpath -m "$root")/_work/"
what=${WHAT:-quests}; name=${NAME:-soak-$cls}; log="$root/_work/logs/$name.log"; timeout $((time + 120)) "$godot" --path "$(cygpath -m "$snap")/godot" --position -4000,-4000 --resolution 640x360 --disable-vsync --max-fps 160 -- --try=$what --hero=$cls --tag=$name --noshots --save --speed=${SPEED:-4} --time=$time "$@" > "$log" 2>&1
echo "== $name"; grep -aE "\[quests\] ($cls|TROUBLE|open|!)|\[quests\]   (died|a fight)|\[crawl\] [^0-9]|FAILED|xception|SCRIPT" "$log" | cut -c1-420 | tail -${TAIL:-40}
