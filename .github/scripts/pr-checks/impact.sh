#!/usr/bin/env bash
# Uticaj izmene na druge module (backend/Modules/CodeMap). Ako analiza ne uspe, impact.json
# se ne pravi, a komentar tada kaže da uticaj nije proveren.
set -e
set -o pipefail

CLI=backend/Modules/CodeMap/CodeMap.Cli
OUT=backend/Host.Api/bin/Debug/net10.0

gh api --paginate "repos/$REPO/pulls/$PR/files?per_page=100" --jq '.[]' | jq -s '.' > files.json

# Debug, jer Release ne beleži linije vitičastih zagrada, pa su opsezi metoda kraći.
dotnet build backend/Host.Api --configuration Debug
dotnet build "$CLI" --configuration Debug
dotnet "$CLI/bin/Debug/net10.0/CodeMap.Cli.dll" "$OUT" files.json impact.json
