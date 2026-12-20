# Scythe Swing Sync

Makes the scythe feel right: the swing you see is the cut you get, and a sweep only takes the plants you meant to harvest.

## Features

**Swing and harvest stay in sync**
- In vanilla, every scythe swing locks you in for a full 2 seconds and plays a second, useless swing after the grass is already cut. With this mod the swing ends right after the cut when you let go, so you can swing again straight away.
- Hold the button to keep mowing. Each cut lasts exactly one swing of the animation, so the blade always lands at the moment the grass goes, with no drift over time.
- Works in first person, immersive first person and third person.

**Follows the Tool Mining Speed world setting**
- Vanilla ignores this setting for the scythe. Now the whole swing scales with it: the swoosh sound, the cut and the animation. At 200% you mow twice as fast, at 50% half as fast, and everything stays in sync.

**Safe sweeps: only the same kind of plant**
- A scythe cut takes the block you aim at plus up to 5 more nearby. In vanilla those extra blocks can be anything the scythe can cut, so harvesting ripe crops also kills nearby seedlings, and mowing grass can take your crops and reeds.
- With this mod the extra blocks always match what you aimed at:
  - **Crops:** same crop and same ripeness. Aim at a ripe carrot and only ripe carrots are taken. Seedlings, other crops and grass are left alone.
  - **Grass:** tall grass and frosted tall grass count as one kind. Mowing grass never takes crops or reeds.
  - **Reeds, papyrus, tule, horsetail:** only the same plant, on land or in water.
- Aiming at an unripe crop on purpose still works. It takes only unripe crops of that same type.

**Unchanged from vanilla**
- Trim grass / Remove grass modes, durability cost (1 per extra block), the number of extra blocks, land claim checks and drops all work as before.
- All metals still differ only in durability. The game gives every metal the same cutting speed and reach.

## Installation
Drop the zip into your `Mods` folder. Needed on the client. It's recommended on the server too: a server-side safety check makes sure a cut is never lost to lag, and the same-kind filter runs where blocks are broken, which is the server (in singleplayer this is automatic).

Requires Vintage Story 1.22.

## Compatibility
Tested and compatible with these mods, which also change tools or the scythe:
- **Toolsmith:** tinkered scythes (head, handle, binding) get the same swing sync and filtering.
- **Smithing Plus:** scythe repair and smithing work as normal.
- **Knapster:** works alongside it. With this mod installed, the scythe's swing timing comes from this mod, so Knapster's Easy Harvesting speed slider no longer changes how long a scythe swing lasts. Use the Tool Mining Speed world setting instead.
- **Dana Tweaks:** works alongside it, including Branch Cutter. If you turn on its Scythe More option, the extra plants it adds follow the same-kind rule too.
- **VintageE:** the matter scythe gets the swing sync, and its wider red-matter sweep follows the same-kind rule.
- **Auto Map Markers:** markers still trigger when the scythe cuts.
- **Immersive Modular Backpacks:** scythes still fit tool slots as normal.

Other mods that add their own scythes based on the vanilla scythe should work automatically.
