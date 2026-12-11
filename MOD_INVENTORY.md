# Owner mod archive — LongYinLiZhiZhuan

This archive preserves **14 Melon mod DLLs + 1 custom translator endpoint DLL** from the installed collection. The older installed binaries are preserved as-is, not replaced with rebuilds. Checksums are in `MOD_SHA256SUMS.txt`. No game/save files or third-party mod binaries are included.

## Earlier mods

| Installed binary | Source folder | Project available |
| --- | --- | --- |
| `Mods/EasyAffinity.dll` | `EasyAffinity/` | Yes |
| `Mods/ExploreMapReveal.dll` | `ExploreMapReveal/` | Yes |
| `Mods/LongYinStatEditor.dll` | `StatEditor/` | Yes: `LongYinStatEditor.csproj` |
| `Mods/ManualPatience.dll` | `ManualPatience/` | Yes |
| `Mods/MapWeatherVisuals.dll` | `MapWeatherVisuals/` | Yes |
| `Mods/NpcMartialLessons.dll` | `NpcMartialLessons/` | Yes |
| `Mods/PlayerAcupointGuard.dll` | `PlayerAcupointGuard/` | Yes |
| `Mods/PracticeExcellent.dll` | `PracticeExcellent/` | Yes |
| `Mods/SectManualExp.dll` | `SectManualExp/` | Yes |
| `Mods/UnifiedMods.dll` | `UnifiedMods/` | Yes |
| `Mods/UnremittingBreakthrough.dll` | `UnremittingBreakthrough/` | Yes |
| `UserLibs/Translators/MidasDeepSeek.dll` | `AutoTranslator/MidasEndpoint.cs` | **No original project/build file found**; DLL and source preserved |

The eleven Melon projects share `UnifiedMods/ModBuild.props` and helper sources. Keep the sibling folders together when rebuilding. `UnifiedMods` also contains settings UI and modules such as auto-battle, auction restock, city events, breakthrough choices and NPC helpers.

`StatEditor/` includes the in-game mod source plus a Python/Tkinter offline save editor. `Stat Editor.command` is its macOS launcher, not a game launcher. The Python editor is included as source only; **no saves or its Backups directory are included**. Running it and applying edits is a separate user action, not part of installation/publication.

## Newer mods

- `Mods/AchievementEnabler.dll` — source/project/tests under `AchievementEnabler/`.
- `Mods/RandomEnemies5x.dll` — source/project/tests under `RandomEnemies5x/`.
- `Mods/YingtianAcademyCatalog.dll` — source/project/tests under `YingtianAcademyCatalog/`.

## Build older Melon projects

With your own compatible game/MelonLoader interop DLLs beside these folders:

```bash
bash UnifiedMods/build.sh
```

Output is `UnifiedMods/staging/*.dll`; it does not replace the installed DLLs or control the game. Rebuilding is not required to preserve/use the archived binaries. A successful compile does not establish runtime compatibility or byte-identical correspondence to the installed binaries.

The Midas endpoint depends on XUnity and an external API. See `AutoTranslator/README.md`; do not place its DLL in `Mods/`.

## Deliberately excluded

- `DragonSongUIMod.dll` (metadata author Krysstitan), its JSON resources, and XUnity plugin/dependency DLLs: third-party distribution, not owner-authored mods. Obtain them separately from their original distributions.
- `AutoTranslator/Midas.key`, actual `Config.ini`, profiles, translation caches, `UserData/` preferences and logs.
- Game executables/assemblies/assets, generated interop assemblies and `MapWeatherVisuals/level3.before-weather-patch` (a game-asset backup).
- Save files, `StatEditor/Backups`, old `.bak` DLL copies, `bin/`, `obj/`, build staging, debugging symbols and private agent folders.

No game process or UI was controlled for this publication. No network translation request, save edit, or gameplay test is part of the archive verification.
