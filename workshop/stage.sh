#!/usr/bin/env bash
# Build the two runtime files for a manual update to the existing Workshop listing.
set -euo pipefail
cd "$(dirname "$0")/.."
: "${MeterPath:?Set MeterPath to the installed CombatStats.dll}"
test -f "$MeterPath"
dotnet build SlayTheNoob.csproj -c Release
dest=bin/workshop/content
mkdir -p "$dest"
cp bin/Release/net9.0/SlayTheNoob.{dll,json} "$dest/"
cp assets/workshop-cover.png bin/workshop/image.png
cp workshop/description.txt workshop/workshop.json bin/workshop/
echo "Staged mod in $dest. No upload performed."
