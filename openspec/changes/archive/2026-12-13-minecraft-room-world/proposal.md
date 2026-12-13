## Why

The Minecraft filter builds its cube world only from the live depth map: 6 cm cubes outlined in dark edges read as fine bathroom tiles rather than Minecraft blocks, walls and floors are noisy, and object edges tear. Headset captures at 6 / 12.5 / 25 cm showed that 25 cm cubes read clearly as Minecraft, but only if the big surfaces are stable. The wearer has set up their room on the headset (Space Setup), and MRUK is already a project dependency, so the room's walls, floor, ceiling and labelled furniture can give a clean, stable block world.

## What Changes

- Add a static room layer built once from the headset's room scan (MRUK): walls, floor, ceiling, doors, windows and labelled furniture become 25 cm blocks on a room-fixed grid.
- Each scanned surface type gets a Minecraft block texture (16x16 pixel art from a CC0 pack), lightly tinted by the camera colour at that place.
- Keep the live depth layer for whatever the scan does not hold (people, pets, moved or new objects), at 12.5 cm cubes coloured from the camera as today. People stay camera-coloured cubes in this change.
- Combine the two layers per pixel: the nearer surface wins, and live depth that agrees with the room scan is drawn by the room layer.
- Remove the dark outlines between cubes; cube shape comes from face shading only.
- Warm, torch-like light around lamps from the scan, to match the reference look.
- Fall back to today's depth-only world when there is no room scan, with a short notice.

## Capabilities

### New Capabilities
- `minecraft-room-world`: room-scan block layer, block textures per scanned label, two-layer composition with live depth, cube sizes, no outlines, warm lamp light, and fallback without a room scan.

### Modified Capabilities
<!-- None in openspec/specs yet. The unarchived change minecraft-world-filter defines `minecraft-filter`; its "Minecraft look of the cubes" (dark edges) and "Real 3D cube world" (about 8 cm cubes) requirements are superseded by this change and must be reconciled when both are archived. -->

## Impact

- `Assets/Scripts/MinecraftWorld.cs`: load the room scan, build and own the room layer, pass layer data to the shader.
- `Assets/Shaders/HyperDreamMinecraftWorld.shader`: block textures, two-layer composition, outlines removed, lamp light.
- New room block builder script and block texture atlas (`Assets/Textures/`, CC0 licence notice).
- `Assets/Editor/HyperDreamSceneBuilder.cs`: MRUK setup in the generated scene, atlas wiring.
- Dependencies: `com.meta.xr.mrutilitykit` 209 (already in `Packages/manifest.json`), scene permission (already requested).
- Performance: one extra mesh draw and texture lookups; must keep the 66 fps floor.
