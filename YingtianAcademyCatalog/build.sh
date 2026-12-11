#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
dotnet build YingtianAcademyCatalog/YingtianAcademyCatalog.csproj -c Release --nologo
dotnet run --project YingtianAcademyCatalog/Tests/Tests.csproj -c Release --nologo
if [[ "${1:-}" == "--install" ]]; then
  target=Mods/YingtianAcademyCatalog.dll
  if [[ -f "$target" ]]; then
    mkdir -p YingtianAcademyCatalog/backups
    cp -p "$target" "YingtianAcademyCatalog/backups/YingtianAcademyCatalog.$(date +%Y%m%d-%H%M%S).dll"
  fi
  cp YingtianAcademyCatalog/bin/Release/net6.0/YingtianAcademyCatalog.dll "$target"
  cmp YingtianAcademyCatalog/bin/Release/net6.0/YingtianAcademyCatalog.dll "$target"
  shasum -a 256 "$target"
  echo 'Installed on disk only. Human controls game; catalogue starts at the next native shop generation after mod loading.'
fi
