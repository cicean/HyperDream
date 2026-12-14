## Why

The first Minecraft filter stacked three sources of blocks: room-scan boxes, live depth cubes and (unfinished) block memory. Each had its own block size, colour and texture rule, and wherever two of them met the headset showed a fault: a fridge textured on one half only, a kitchen island cut open, a lattice in front of a wall, round patches on floor and ceiling. These could not be tuned away. The filter must also work outdoors, where there is no room scan at all.

## What Changes

- **BREAKING** Remove the current Minecraft filter code: the room-scan block layer, furniture boxes, label-to-block table, lamp light, person cubes and the "set up your room" notice.
- Rebuild the filter as one pass with one source of blocks (live environment depth) and one colour rule for the whole view.
- Colour rule: each block face takes one real colour from the camera (averaged over the face, reduced to a few steps), multiplied by a neutral 16x16 pixel grain and by face shading.
- Beyond the reach of depth (far buildings, trees, sky), draw block cells fixed in world direction, with the same colour rule.
- Abandon the unfinished changes `minecraft-block-memory` and `minecraft-world-filter`; nothing from them is carried over.
- First version is judged indoors on the headset; the street check follows once the indoor look is accepted.

Out of scope: block memory, room scan, special handling of people, choosing textures by hue, new texture packs (for example Kenney). The last two are a later comparison.

## Capabilities

### New Capabilities
- `minecraft-pixel-view`: the Minecraft filter as a single block view built from live depth and real camera colour, indoors and outdoors.

### Modified Capabilities
- `minecraft-room-world`: all requirements removed; replaced by `minecraft-pixel-view`.

## Impact

- Deleted: `MinecraftRoom.cs`, `MinecraftObjects.cs`, `MinecraftBlockTable.cs` and its asset, `HyperDreamMinecraftRoom.shader`, `HyperDreamMinecraftBlock.shader`, their materials, and any helper used only by them.
- Rewritten: `MinecraftWorld.cs`, `HyperDreamMinecraftWorld.shader`, `HyperDreamMinecraftCommon.cginc`, `MinecraftOverlay.prefab`, the Minecraft part of `HyperDreamSceneBuilder.cs`.
- Kept: the filter entry (`Minecraft.asset`), its sounds, the CC0 texture atlas and its licence file.
- The filter no longer uses MRUK room data or the person detector.
- Main spec `minecraft-room-world` is retired at archive time.
