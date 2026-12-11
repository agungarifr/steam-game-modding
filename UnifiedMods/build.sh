#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
staging=UnifiedMods/staging
mkdir -p "$staging"
for name in EasyAffinity ExploreMapReveal LongYinStatEditor ManualPatience MapWeatherVisuals NpcMartialLessons PlayerAcupointGuard PracticeExcellent SectManualExp UnremittingBreakthrough UnifiedMods; do
    folder="$name"
    if [[ "$name" == LongYinStatEditor ]]; then folder=StatEditor; fi
    dotnet build "$folder/$name.csproj" -c Release --nologo
    cp "$folder/bin/Release/net6.0/$name.dll" "$staging/$name.dll"
done
