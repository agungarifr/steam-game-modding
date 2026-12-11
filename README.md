# LongYinLiZhiZhuan — Steam game mods

Game-specific branch of [agungarifr/steam-game-modding](https://github.com/agungarifr/steam-game-modding).
Each game uses its own branch; this branch is **LongYinLiZhiZhuan**.

## Included mods

- **[Achievement Enabler](AchievementEnabler/README.md)** — bypasses the cheated-flag gate only while recording legitimate gameplay achievement progress. Does not unlock everything or invent progress; native difficulty/Steam requirements remain.
- **[Random Enemies 5x](RandomEnemies5x/README.md)** — changes both maximum random-enemy strength/count sliders from +100% (2x) to +400% (5x), including their underlying difficulty getters.
- **[Yingtian Academy Catalog](YingtianAcademyCatalog/README.md)** — Academy-only normal-manual catalogue, highest skill tier first, native book pricing and quality rolls, normal restock schedule. Current base data contains 1,043 visible skills.

Source, offline tests, build scripts, native-evidence checks and our compiled plugin DLLs are included. Game binaries/assets, saves, logs, generated IL2CPP assemblies, MelonLoader dependencies and private workspace files are intentionally excluded. Older unrelated local mods are not part of this initial publication.

## Install

Requires your own Windows game installation and compatible **MelonLoader 0.7.3 / IL2CPP**. The local development environment used CrossOver on macOS; native Windows gameplay has not been independently verified.

Copy the desired DLL(s) from this branch's `Mods/` into your game's `Mods/` folder. Keep a backup of your own saves. The user controls when to close/start the game; nothing here launches, stops or restarts it. A copied DLL is not hot-loaded into an already-running process.

Read each mod's README for activation conditions and runtime log markers. In particular, an existing Academy save keeps its current stock until the next native building/shop restock after the mod is loaded.

## Build and test

Place the source directories in your own game root, beside your existing `MelonLoader/` folder. Builds reference the local interop/loader DLLs, which are not redistributed.

```bash
bash AchievementEnabler/build.sh
bash RandomEnemies5x/build.sh
bash YingtianAcademyCatalog/build.sh

dotnet run --project AchievementEnabler/Tests/Tests.csproj -c Release
dotnet run --project RandomEnemies5x/Tests/Tests.csproj -c Release
dotnet run --project YingtianAcademyCatalog/Tests/Tests.csproj -c Release
```

Plugins target .NET 6; offline tests target .NET 10. `--install` on a build script copies that mod into the local game `Mods/` directory and backs up any existing target DLL. It does not control the game.

Native verifiers read your local `GameAssembly.dll` (and Academy resources) without executing it. Dependencies: Python `pefile`, `capstone`, and, for Academy, `UnityPy`.

## Verification limits

Builds and managed offline tests are not proof of native Harmony hook execution, successful gameplay transactions, performance, or Steam achievement delivery. Those require user-run gameplay. The inspected game binary SHA256 is recorded in each mod's documentation; re-check compatibility after game updates.
