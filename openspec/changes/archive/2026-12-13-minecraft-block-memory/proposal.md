## Why

The Minecraft filter's live cubes are rebuilt every frame, per pixel, from the current depth map and one camera picture. Both cover only a central rectangle of the view and lag the head by tens of milliseconds, so while the wearer turns their head a "window" slides across the view: inside it live cubes show what is really there (the fridge), outside it only the room-scan blocks remain (the wall behind the fridge). Raw passthrough has no such frame because the system compositor draws it full-view and re-projected every frame; the app cannot use that image. Using both cameras does not fix this either, since their union is only slightly wider than one camera. The only fix is to remember what has been seen: blocks must persist in the world after they leave the camera's view.

## What Changes

- Add a dense voxel volume around the wearer (default 128 x 64 x 128 blocks of 0.25 m, about 32 x 16 x 32 m), anchored to the world and re-centred in whole blocks as the wearer walks.
- Each frame, write the depth map and camera colour into the volume on the GPU. Blocks stay after they leave the camera's view. A block is removed only when several new depth frames keep seeing through it.
- Do not write inside detected person boxes, so people leave no ghost blocks in the air.
- Draw the volume by stepping each eye's ray through it: real 3D cubes with correct stereo parallax, visible side faces, the existing palette and face shading.
- Add voxel ambient occlusion: corners and contact edges are darkened from neighbouring block occupancy.
- With a room scan, seed the volume from the room blocks at start-up. The room mesh layer stays.
- Optional stereo colour fill-in: where one camera is blocked or near its edge, take the colour from the other camera. Off by default.
- New live-tuning keys: `blockMemory`, `voxelSize`, `voxelAO`, `stereoColour`, `memoryForget`. `blockMemory: 0` returns to today's per-pixel live layer.
- Record an FPS baseline with each of `blockMemory`, `voxelAO` and `stereoColour` on and off, for later tuning.

Out of scope: outdoor and scan-free layers (ground, sky, distant ring; a later change B), 3D posed people (a later change C), stereo disparity matching to improve depth (it repeats the Depth API, and the earlier per-eye outline trial found sparse matches on flat surfaces), saving the volume across launches, and performance optimisation beyond keeping the filter usable.

## Capabilities

### New Capabilities
- `minecraft-block-memory`: a world-anchored voxel volume that accumulates live depth and camera colour, persists blocks outside the camera's view, excludes people, and is drawn as stereo 3D cubes with voxel ambient occlusion.

### Modified Capabilities
<!-- None yet: openspec/specs/ is empty. minecraft-room-world's "Live layer for people and changes" requirement is replaced in behaviour while blockMemory is on; once minecraft-room-world is archived, this change's spec will be rebased to MODIFY that requirement. -->

## Impact

- New: a voxel volume component (C#), a compute shader that writes depth and colour into it, and a render shader that walks rays through it.
- Changed: `MinecraftWorld` (owns the volume, passes person boxes and room blocks, tuning keys), the live sphere material/shader path in `HyperDreamMinecraftWorld.shader`, and `HyperDreamSceneBuilder` (wiring and defaults).
- Uses the existing left and right `PassthroughCameraAccess` cameras from `CameraFrameDisplay`, the environment depth texture, and `PersonDetector.CopyTargets`.
- GPU memory: about 8 MB for the default volume. GPU time is the main risk; FPS is already 45-60/72 today.
- Relation to other changes: builds on the uncommitted `minecraft-room-world` change, which is to be closed and archived first.
