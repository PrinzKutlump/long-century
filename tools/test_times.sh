#!/usr/bin/env bash
# Usage: bash tools/test_times.sh <batch> <size>
# Times each C# test class in one batch. Classes are the *Tests.cs files, sorted in C locale.
set -u
cd "$(dirname "$0")/.."
P=sim/LongCentury.Tests/LongCentury.Tests.csproj
dotnet build "$P" -v q >/dev/null 2>&1 || { echo "build failed"; exit 1; }
ls sim/LongCentury.Tests/*Tests.cs | xargs -n1 basename | sed 's/\.cs$//' | LC_ALL=C sort \
  | sed -n "$((($1 - 1) * $2 + 1)),$(($1 * $2))p" \
  | while read -r c; do
      s=$(date +%s)
      dotnet test "$P" --no-build --filter "FullyQualifiedName~$c" >/dev/null 2>&1; rc=$?
      echo "$c $(( $(date +%s) - s ))s rc=$rc"
    done
