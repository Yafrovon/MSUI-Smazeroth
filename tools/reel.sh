#!/usr/bin/env bash
# Films one fight at sixty pictures a second, with sound: tools/reel.sh <name> <options for --try=film>. The clip is _work/reel/<name>.mp4, cut to the fight. Needs ffmpeg, see FFMPEG.
root="$(cd "$(dirname "$0")/.." && pwd)"; godot="${GODOT:-godot}"; ff="${FFMPEG:-ffmpeg}"
name=$1; shift; out="$root/_work/reel"; mkdir -p "$out"; log="$out/$name.log"; cd "$root"
timeout ${LIMIT:-590} "$godot" --path godot --position -4000,-4000 --resolution ${SIZE:-1920x1080} --write-movie "$(cygpath -m "$out")/$name.avi" --fixed-fps 60 -- --try=film --nohints --noshots --tag=reel "$@" 2>&1 | head -400 > "$log"; grep -aE "\[film\]|FAILED|xception" "$log" | sed "s/^/$name: /" | cut -c1-260 | head -5
a=$(grep -aoE "film\] from [0-9]+" "$log" | grep -oE "[0-9]+$"); b=$(grep -aoE "film\] to [0-9]+" "$log" | grep -oE "[0-9]+$"); [ -n "$a" ] && [ -n "$b" ] || { echo "$name: no fight in the film"; exit 1; }
"$ff" -v error -y -i "$out/$name.avi" -ss $(awk "BEGIN{print $a/60}") -t $(awk "BEGIN{print ($b-$a)/60}") -c:v libx264 -preset fast -crf 22 -pix_fmt yuv420p -c:a aac -b:a 192k "$out/$name.mp4" && rm -f "$out/$name.avi"; ls -la "$out/$name.mp4" | awk '{print $5/1e6 " MB"}'
