#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
dotnet build RandomEnemies5x/RandomEnemies5x.csproj -c Release --nologo
if [[ "${1:-}" == "--install" ]]; then
  target=Mods/RandomEnemies5x.dll
  if [[ -f "$target" ]]; then
    mkdir -p RandomEnemies5x/backups
    cp -p "$target" "RandomEnemies5x/backups/RandomEnemies5x.$(date +%Y%m%d-%H%M%S).dll"
  fi
  cp RandomEnemies5x/bin/Release/net6.0/RandomEnemies5x.dll "$target"
  cmp RandomEnemies5x/bin/Release/net6.0/RandomEnemies5x.dll "$target"
  echo 'Installed. Restart through Steam; set BOTH enemy sliders fully right before New Game.'
fi
