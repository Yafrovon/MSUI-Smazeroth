#!/usr/bin/env bash
# Films the big moments of one class: tools/moments.sh <class> <name> [numbers, such as 1,4] [first number]. Clip and sheet: _work/moments/<name>.mp4 and .jpg, eight pictures of each moment. SIZE: 960x540 for looking, 1920x1080 for showing.
root="$(cd "$(dirname "$0")/.." && pwd)"; main="$(cd "$(git -C "$root" rev-parse --git-common-dir)/.." && pwd)"; godot="${GODOT:-godot}"; ff="${FFMPEG:-ffmpeg}"
export LEGENDS_WORK="$(cygpath -m "$main")/_work/"; out="$main/_work/moment-films"; mkdir -p "$out"; c=$1; n=$2; cd "$root"
timeout ${LIMIT:-110} "$godot" --path godot --position -4000,-4000 --resolution ${SIZE:-960x540} --write-movie "$(cygpath -m "$out")/$n.avi" --fixed-fps ${FPS:-30} -- --try=moments --realm=ramparts --hero=$c --level=62 --nohints --noshots ${3:+--n=$3} --first=${4:-0} $OPTS 2>&1 | head -500 > "$out/$n.log"
grep -aE "rror|xception|FAILED|no body" "$out/$n.log" | grep -v "PagedAlloc" | head -${LINES_MAX:-8} | cut -c1-300
python "$root/tools/moments.py" "$out" "$n" "$ff" ${FPS:-30}
