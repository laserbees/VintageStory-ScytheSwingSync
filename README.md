# Scythe Swing Sync (Vintage Story mod)

A code mod for **Vintage Story 1.22** that makes the scythe feel right: the swing you see is the cut
you get, and a sweep only takes the plants you meant to harvest.

## Features

**Swing and harvest stay in sync**
- In vanilla, every scythe swing locks you in for a full 2 seconds and plays a second, useless swing
  after the grass is already cut. With this mod the swing ends right after the cut when you let go,
  so you can swing again straight away.
- Hold the button to keep mowing. Each cut lasts exactly one swing of the animation, so the blade
  always lands at the moment the grass goes, with no drift over time.
- Works in first person, immersive first person and third person.

**Follows the Tool Mining Speed world setting**
- Vanilla ignores this setting for the scythe. Now the whole swing scales with it: the swoosh sound,
  the cut and the animation.

**Safe sweeps: only the same kind of plant**
- A scythe cut takes the block you aim at plus up to 5 more nearby. In vanilla those extra blocks can
  be anything the scythe can cut, so harvesting ripe crops also kills nearby seedlings, and mowing
  grass can take your crops and reeds. With this mod the extra blocks always match what you aimed at:
  - **Crops:** same crop and same ripeness. Aim at a ripe carrot and only ripe carrots are taken.
  - **Grass:** tall grass and frosted tall grass count as one kind. Mowing grass never takes crops or reeds.
  - **Reeds, papyrus, tule, horsetail:** only the same plant, on land or in water.

**Unchanged:** Trim grass / Remove grass modes, durability cost, the number of extra blocks, land
claim checks and drops.

## Installing

Download `LaserbeesScythe-<version>.zip` from this repository's [Releases](../../releases) and drop
it, still zipped, into your `VintagestoryData\Mods` folder. On a multiplayer server, install it on
the server and on every client. In singleplayer you only install it once.

## Compatibility

Tested with Toolsmith, Smithing Plus, Knapster, Dana Tweaks, VintageE (including the dark and red
matter scythes), Auto Map Markers and Immersive Modular Backpacks.

- **Knapster:** the scythe's swing timing comes from this mod, so Knapster's Easy Harvesting speed
  slider no longer changes scythe swings. Use the Tool Mining Speed world setting instead.
- Other mods' scythes that subclass the vanilla `ItemScythe` are picked up automatically, including
  ones that override the cut with a wider sweep. There is no hard dependency on any of these mods.

## How it works

All changes are Harmony patches on the vanilla `ItemScythe` / `ItemShears` classes
(`src/ScythePatches.cs`).

- **Vanilla timing:** the swoosh plays at 0.75s and the cut happens at 1.05s. On the client the
  action always runs 2.0s and refuses to cancel when the mouse is released. The `scythe` hit
  animation is a 26 frame loop at speed 0.5 (1.733s), with the forward swing between frames 10 and 16.
- **Swing timing (client):** `OnHeldAttackStep` ends the action at 1.2s once the mouse is released,
  or after exactly one animation loop while it is held, and pins the running hit animation
  (third person, `-fp` and `-ifp` variants) to the frame matching the action timer.
- **Tool speed (both sides):** the time passed into the vanilla step/stop code is multiplied by the
  world's `toolMiningSpeed`, and the hit animation's speed is scaled by the same amount. The value is
  read from the world config because `GlobalConstants.ToolMiningSpeedModifier` is only set on the server.
- **Lag safety (server):** if the client's stop arrives when the server timer is just short of the
  cut time, the cut is still done.
- **Same-kind filter (server):** while a scythe cut runs (`ItemScythe.performActions`,
  `ItemShears.OnBlockBrokenWith`, and any subclass override of it), `ItemScythe.CanMultiBreak`
  only accepts blocks of the same kind as the aimed block (see `CropFilter.KindOf`).

## Building from source

Requires the .NET 10 SDK and the game installed, since the project references the game's own DLLs.

```
dotnet build -c Release
```

The project looks for the game in `%APPDATA%\Vintagestory`. If it is elsewhere, pass the path in:

```
dotnet build -c Release -p:VintageStoryPath="D:\Path\To\Vintagestory"
```

To package a release, zip `LaserbeesScythe.dll` and `modinfo.json` from `bin\Release\net10.0`
(no folder inside the zip) as `LaserbeesScythe-<version>.zip`.

### Project layout

- `modinfo.json`: mod metadata (id `laserbeesscythe`)
- `src/ScytheModSystem.cs`: applies the Harmony patches
- `src/ScythePatches.cs`: all patches and the timing/filter logic
- `MODPAGE.md`: the text used for the mod's page on the mod site

## License

MIT, see [LICENSE](LICENSE).
