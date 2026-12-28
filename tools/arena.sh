#!/usr/bin/env bash
# Bakes an arena out of the client into _work/world. Usage: tools/arena.sh nagrand | bladesedge | lordaeron. Then run python tools/arena.py for its music.
cd "$(dirname "$0")/.."; case "$1" in nagrand) map=PVPZone05;; bladesedge) map=bladesedgearena;; lordaeron) map=PVPLordaeron;; *) echo "nagrand, bladesedge or lordaeron"; exit 1;; esac
[ -e "_work/world/$1/world.json" ] && { echo "$1 is there already"; exit 0; }
[ -e _work/bin/compiler/Arpg.PackBuilder.exe ] || dotnet build src/Arpg.PackBuilder -c Release -nologo -v q -o _work/bin/compiler || exit 1
_work/bin/compiler/Arpg.PackBuilder.exe vanilla-world --client-data "$(tr -d '\r\n' < _work/client.txt)/Data" --output "_work/world/$1" --map "$map" --all
