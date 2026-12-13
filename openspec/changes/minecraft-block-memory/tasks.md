## 1. Volume data and re-centring

- [ ] 1.1 Add a voxel volume component: 3D colour and state textures (default 128 x 64 x 128, 0.25 m), grid aligned to the room grid when a scan exists, otherwise to the tracking origin; reallocate on `voxelSize` change
- [ ] 1.2 Implement wrapping re-centring (shift by whole blocks when the wearer moves more than a quarter of the volume; clear slices that leave) and expose the grid transform and wrap offset to shaders
- [ ] 1.3 EditMode tests for world-to-voxel addressing, wrapping and re-centring

## 2. Writing depth and colour

- [ ] 2.1 Compute shader: for depth samples at reduced resolution, add a hit at the surface block and blend its colour from the camera picture (only well inside the picture)
- [ ] 2.2 Add see-through counts for blocks in front of each surface; clear blocks whose see-throughs exceed hits; apply `memoryForget` decay
- [ ] 2.3 Skip hits inside person boxes from `PersonDetector.CopyTargets` (padded), while still counting see-through

## 3. Rendering

- [ ] 3.1 Live shader path with `blockMemory` on: 3D DDA ray walk per eye through the volume, stop at the first solid block, write colour and `SV_Depth`; reuse palette, block texture and face shading
- [ ] 3.2 Voxel ambient occlusion from neighbour occupancy at the hit face, switchable with `voxelAO`
- [ ] 3.3 Keep `blockMemory: 0` drawing today's per-pixel live layer; switch live through tune.json

## 4. Room seeding and wiring

- [ ] 4.1 Seed the volume from the room blocks at start-up (solid, high hit count, texture mean colour)
- [ ] 4.2 Wire the volume and new tune keys (`blockMemory`, `voxelSize`, `voxelAO`, `stereoColour`, `memoryForget`) in `MinecraftWorld` and `HyperDreamSceneBuilder`; rebuild the scene and APK

## 5. Optional stereo colour

- [ ] 5.1 Pass the second camera's picture and pose to the shaders; with `stereoColour: 1` take colour from the camera that sees the block nearer its picture centre

## 6. Headset checks (each confirmed by the wearer)

- [ ] 6.1 360-degree head turn indoors: the fridge stays, no sliding rectangle
- [ ] 6.2 Move an object away: its blocks clear within a few seconds; walk several metres: blocks do not jump
- [ ] 6.3 A person walks past: no lasting blocks along their path
- [ ] 6.4 Stereo and side faces of blocks at an angle; room corner with `voxelAO` 1 vs 0; block at a camera edge with `stereoColour` 1 vs 0
- [ ] 6.5 Record an FPS baseline (VrApi FPS and GPU %, casting off, same scene and pose) for `blockMemory`, `voxelAO` and `stereoColour` each on and off, plus `voxelSize` 0.125 / 0.25 / 0.5; write the table into design.md
- [ ] 6.6 Choose defaults from the checks and the FPS table, with the wearer's agreement; update design.md and the spec if behaviour differs

## 7. Carried over from minecraft-room-world (archived)

- [ ] 7.1 Room blocks stay fixed to the room during head turns and walking (room-world 3.3)
- [ ] 7.2 Warm stepped light from scanned LAMP anchors, checked with a scanned lamp (room-world 4.4)
- [ ] 7.3 No-scan fallback: with `noScan: 1` or no room scan, live layer at 25 cm and the Space Setup notice shows (room-world 5.3)
- [ ] 7.4 Room-layer acceptance on the headset: walls straight and still, furniture readable as blocks, a person in front, no grid lines; screenshots reviewed by the wearer (room-world 6.2)
- [ ] 7.5 Reach at least 66 fps over 30 s with the room layer and live layer (measured 45-60 fps, GPU about 89%, while casting), or agree a new target with the wearer
