#!/usr/bin/env bash
# Builds the game, prints only what went wrong, and fails when it failed.
cd "$(dirname "$0")/../godot"; out=$(dotnet build Legends.csproj -nologo -v q 2>&1); ok=$?
echo "$out" | grep -E "error|Elapsed" | sed 's/\[C:.*//; s/.*Legends-of-Azeroth.//' | sort -u | head -${1:-40}; exit $ok
