#!/usr/bin/env bash
# Joins stretches of clips into one film: tools/reel-cut.sh <film> <clip>:<from second>:<seconds>… → _work/reel/<film>.mp4. Every stretch fades in and out quickly.
cd "$(dirname "$0")/../_work/reel"; ff="${FFMPEG:-ffmpeg}"; film=$1; shift; in=(); f=""; c=""; i=0
for p in "$@"; do IFS=: read -r n a l <<< "$p"; o=$(awk "BEGIN{print $l-.3}"); in+=(-ss "$a" -t "$l" -i "$n.mp4"); f+="[$i:v]setpts=PTS-STARTPTS,fade=t=in:d=.25,fade=t=out:st=$o:d=.3,format=yuv420p,setsar=1[v$i];[$i:a]asetpts=PTS-STARTPTS,afade=t=in:d=.25,afade=t=out:st=$o:d=.3[a$i];"; c+="[v$i][a$i]"; i=$((i+1)); done
"$ff" -v error -y "${in[@]}" -filter_complex "$f${c}concat=n=$i:v=1:a=1[v][a]" -map "[v]" -map "[a]" -c:v libx264 -preset medium -crf ${CRF:-21} -c:a aac -b:a 192k -movflags +faststart "$film.mp4"; "$ff" -i "$film.mp4" 2>&1 | grep Duration; ls -la "$film.mp4" | awk '{print $5/1e6 " MB"}'
