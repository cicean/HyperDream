## Context

The Minecraft filter has two layers (change `minecraft-room-world`): a static room layer of 25 cm blocks built from the MRUK room scan, and a live layer drawn by an inside-out sphere around the head. For each pixel the live shader samples the environment depth once, finds the cube on the room grid that contains that surface point, colours it from one passthrough camera picture, and writes `SV_Depth`. The live layer therefore exists only inside the depth and camera frames, which are narrower than the display and lag the head. Headset recordings and the wearer's reports show a rectangular "window" sliding with head turns; inside it the fridge appears, outside it the room scan shows wall.

Both passthrough cameras are already opened by `CameraFrameDisplay` (`LeftCamera`, `RightCamera`); the Minecraft shaders sample one picture through `_SceneTex`, `_CamRot`, `_CamPos` and `_CamA`. `PersonDetector.CopyTargets` returns world-space person boxes, already used for larger person cubes. Measured today on Quest 3: 45-60 FPS of 72, GPU about 89-95% with the Minecraft filter and detection on.

## Goals / Non-Goals

**Goals:**
- Blocks seen once stay in place in world space after they leave the camera's view; no sliding rectangle when turning the head.
- Real 3D cubes with correct per-eye parallax and visible side faces.
- Voxel ambient occlusion for a stronger block look.
- People are not written into the memory.
- Every new feature can be switched on and off live for comparison, with an FPS baseline per switch.

**Non-Goals:**
- Outdoor ground, sky and distant ring (change B); 3D posed people (change C).
- Stereo disparity depth.
- Persistence across app launches.
- Final performance tuning (greedy meshing, async scheduling); only what is needed to keep the filter usable for evaluation.

## Decisions

1. **Dense, wearer-centred 3D volume rather than a sparse hash.** A 3D texture (default 128 x 64 x 128 at 0.25 m, about 32 x 16 x 32 m) is written by a compute shader and read by the render shader with plain indexing; neighbour reads for ambient occlusion are cheap. A sparse GPU hash needs probing and allocation on the GPU and is harder to read 26 neighbours from. Cost: about 8 MB with RGBA8 colour plus a small R16 state texture. `voxelSize` changes the block size (0.125 / 0.25 / 0.5) and reallocates the volume.

2. **Volume grid aligned to the room grid.** When a room scan is present, the volume uses the room grid's rotation and origin (`_WorldToGrid`), so memory blocks and room blocks line up. Without a scan, the grid is axis-aligned at the tracking origin.

3. **Writing: hit and see-through counts.** Per block the state holds a hit count and a see-through count. A compute pass reads the depth map at reduced resolution: for each depth sample the block at the surface point gets a hit and its colour is blended towards the camera colour (from `CamPoint`), and blocks along the ray in front of the surface (up to a short distance before it) get a see-through. A block is solid when hits exceed a threshold; it is cleared when see-throughs exceed hits by a margin. `memoryForget` slowly decays both counts so noise fades. Alternatives: a full TSDF (more memory and work, smoother surfaces that are not needed for blocks) or occupancy without see-through (moved objects would never disappear).

4. **Person exclusion.** Depth samples whose surface point is inside a person box (padded as today) are skipped for hits, but still count as see-through for blocks in front of them, so a person walking through a cleared area does not leave blocks. Detection runs at 480-630 ms, so short trails may remain until see-through clears them.

5. **Re-centring.** When the wearer moves more than a quarter of the volume from its centre, the centre shifts by a whole number of blocks; the volume is addressed with a wrapping (toroidal) offset, and slices that leave are cleared. No data copy.

6. **Rendering by ray walking.** The live sphere keeps its role (full view, per eye, writes `SV_Depth`), but instead of one depth sample it walks the eye ray through the volume with a 3D DDA up to a maximum step count, stopping at the first solid block. Face, palette and face shading are reused from today's shader. The room mesh layer still draws; the nearer surface wins through the depth test. Alternative: building a mesh from the volume (greedy meshing) — better for performance later, deferred to tuning.

7. **Voxel ambient occlusion.** At the hit face, read the occupancy of the neighbouring blocks around the face's corners and interpolate a darkening across the face, as block games do. `voxelAO: 0` turns it off.

8. **Room seeding.** At start-up, after the room layer is built, write the room blocks into the volume as solid with a high hit count, coloured by their texture's mean. They can still be cleared by see-through if the room changed.

9. **Optional stereo colour.** With `stereoColour: 1`, colour is taken from whichever camera sees the block nearer the centre of its picture, so blocks at one camera's edge or hidden from it get the other camera's colour. Needs the second camera's picture and pose as extra shader inputs. Off by default.

10. **Fallback.** `blockMemory: 0` keeps today's per-pixel live layer unchanged, so the feature can be compared and rolled back live.

## Risks / Trade-offs

- [GPU time; already at 45-60 FPS] → write at reduced depth resolution, cap DDA steps, measure FPS per switch, defer meshing to tuning.
- [Depth noise leaves floating blocks] → hit threshold, see-through clearing and `memoryForget` decay.
- [Trails behind people because detection is slow] → see-through clearing; padding of person boxes.
- [Camera colour at write time is from a lagging picture] → only blend colour for samples well inside the camera picture.
- [Volume edges: distant objects beyond 16 m are missing] → the room layer still draws; outdoor distance is change B.
- [Wrong alignment between memory and room grids] → derive both from the same `_WorldToGrid`; check on the headset.

## Migration Plan

Default `blockMemory` stays off until the headset checks pass, then the default turns on. Rollback is `blockMemory: 0` live, or reverting the scene builder default.

## Open Questions

- Default volume size and block size after the headset comparison (0.125 / 0.25 / 0.5).
- Whether the room mesh layer is still needed once seeding works, or can be drawn from the volume alone.
