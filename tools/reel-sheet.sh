#!/usr/bin/env bash
# A sheet with pictures out of clips: tools/reel-sheet.sh <pictures a second> <name>… → _work/reel/<name>.jpg
cd "$(dirname "$0")/../_work/reel"; ff="${FFMPEG:-ffmpeg}"; r=$1; shift; for n in "$@"; do "$ff" -v error -y -i $n.mp4 -vf "fps=$r,scale=480:-1,tile=4x8" -frames:v 1 -q:v 3 $n.jpg & done; wait; "$ff" -i $1.mp4 2>&1 | grep -E "Duration|Stream" | cut -c1-160
