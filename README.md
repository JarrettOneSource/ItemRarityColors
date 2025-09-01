# ItemRarityColors (MelonLoader mod)

**What you get**
- .NET Framework **4.7.2** class library
- References via NuGet:
  - `Lib.Harmony` **2.4.1** (compile-only)
  - `LavaGang.MelonLoader` **0.7.1** (compile-only)
- A minimal `MelonMod` entry point
- A Harmony demo patch that avoids compile-time Unity dependencies
- Optional post-build copy into your game's `Mods` folder

## Behavior
- The mod tints only the extruded edges/sides of the item mesh. Front/back faces keep their original material.

## In-game Mod Manager Integration
- Appears in the game's Mods list as "Item Rarity Colors".
- Respects the manager toggle via ES3 key `mod_enabled_ItemRarityColors`.
- Toggle changes take effect immediately and persist on restart.
- Implementation: reflects into `ModLoader.Initialize()` to append a pseudo-mod entry, and reads/writes enablement using the game's ES3 settings.

## Build
1. Open `ItemRarityColors.sln` in Visual Studio 2022 (or JetBrains Rider).
2. Build in Debug or Release. NuGet will restore Harmony and MelonLoader automatically.
3. Option A: Manually copy `src/ItemRarityColors/bin/Release/ItemRarityColors.dll` into your game's `Mods/` folder.
4. Option B (automatic): set the `ML_GAME_DIR` property in `Directory.Build.props` to your game folder (the one that contains the executable). On build, the mod dll will be copied to `<game>\Mods\`.

> If your Unity game is from the 2017-era and uses .NET 3.5, change `<TargetFramework>net472</TargetFramework>` to `net35` in `ItemRarityColors.csproj`, then rebuild.

## Configure the mod
- Edit the assembly attributes in `ModMain.cs`:
  - `[MelonInfo]` (name, version, author)
  - `[MelonGame]` (optional) – uncomment and set to your Game's CompanyName and ProductName to restrict load.

## Notes
- At runtime, MelonLoader provides its own copies of `MelonLoader.dll` and `0Harmony.dll`. This template uses NuGet **compile-only** so your output DLL contains **only your mod**. That avoids duplicate/old copies of Harmony or MelonLoader.
- The example patch intercepts `UnityEngine.Application.Quit()` by name; it is safe even without referencing UnityEngine at compile-time.
