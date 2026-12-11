#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
dotnet build AchievementEnabler/AchievementEnabler.csproj -c Release --nologo
if [[ "${1:-}" == "--install" ]]; then
  target=Mods/AchievementEnabler.dll
  if [[ -f "$target" ]]; then
    mkdir -p AchievementEnabler/backups
    cp -p "$target" "AchievementEnabler/backups/AchievementEnabler.$(date +%Y%m%d-%H%M%S).dll"
  fi
  cp AchievementEnabler/bin/Release/net6.0/AchievementEnabler.dll "$target"
  cmp AchievementEnabler/bin/Release/net6.0/AchievementEnabler.dll "$target"
  echo 'Installed. Restart game through Steam to load the mod.'
fi
