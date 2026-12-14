## 1. Remove the first filter

- [x] 1.1 Delete the room layer, furniture boxes, block table, block shader, their materials and assets, and helpers used only by them
- [x] 1.2 Strip `MinecraftWorld.cs`, the world shader, the common include, the overlay prefab and the scene builder down to an empty Minecraft overlay; the filter no longer starts the person detector or reads room data
- [x] 1.3 Remove or update EditMode tests that covered deleted code; build and EditMode tests pass

## 2. Near blocks from depth

- [x] 2.1 Per-eye full-view pass: follow the eye ray through a world-fixed cube grid and draw the first cube the depth surface occupies, with correct faces and depth
- [x] 2.2 Median depth and push along the ray before snapping to the grid
- [x] 2.3 Keep depth enabled while the filter is active; re-enable within one frame
- [x] 2.4 Live key `voxel` (default 0.125 m)

## 3. Colour rule

- [x] 3.1 One camera colour per block face from an area average, clamped to the picture edge outside the camera picture
- [x] 3.2 Colour steps per channel, live key `posterize` (default 8)
- [x] 3.3 Neutral 16x16 grain with mean 1, point-filtered, CC0, licence file updated; live key `grain`
- [x] 3.4 Face shading: top, front, sides, bottom
- [x] 3.5 Optional light edge shade, live key `edge` (default 0)

## 4. Far cells

- [x] 4.1 Cells fixed in world direction past `far` or where depth is missing, sized to match a near cube at `far`
- [x] 4.2 Same colour rule as near blocks, sky included; live key `far`

## 5. Build and tests

- [x] 5.1 EditMode tests for any pure grid or cell maths added
- [x] 5.2 Android build succeeds with no shader errors; installed on the headset

## 6. Indoor headset check (wearer judges from recordings)

- [ ] 6.1 Fridge, kitchen island and floor each show one block style over the whole surface, in real colours
- [ ] 6.2 Floor, ceiling and all walls: no round patch, hole or unstyled area
- [ ] 6.3 Wall with paintings: no lattice in front of the wall
- [ ] 6.4 Blocks stay put when the head turns; edge flicker recorded and reported
- [ ] 6.5 Person walks through: blocks follow, nothing left behind
- [ ] 6.6 Stereo: near blocks stand in front of far ones
- [x] 6.7 Frame rate measured and reported against the first filter (43-63 fps)
- [ ] 6.8 Wearer chooses `voxel`, `posterize`, `grain` and `edge` from side-by-side captures; defaults updated

## 7. Street check (after the indoor look is accepted)

- [ ] 7.1 Record a walk outside; report how far depth reaches in daylight
- [ ] 7.2 Far cells: buildings, trees and sky in real colours, no seam complaint at the far distance
- [ ] 7.3 Wearer accepts the street look, or the faults are listed for a follow-up change

## 8. Follow-ups after the v2 implementation (not yet done, none verified)

Implementation diverged from the original design: scan labels pick block textures, scan volumes are snapped OBB cubes, flat surfaces keep real colour with a light/dark block pattern, and a depth-fed 3D voxel grid (`MinecraftGrid.compute`, 12 cm cells) turns small and unscanned objects into stacked cubes. Design and spec text still need to be reconciled with this.

- [ ] 8.1 Performance: ~20 fps on Quest 3 against a 72 target; isolate cost (anchor loops, normals, DDA, compute fuse)
- [ ] 8.2 Scanned walls show messy brick stripes; use a calm plain tile for flat walls
- [ ] 8.3 Voxel grid on device: verify no flicker, no stair edges on walls and floor, correct stereo; tune `cube`, `cubeEdge`, `cubeUp`, `cubeDown`
- [ ] 8.4 Fridge and appliances: iron-block style by scan label instead of colour-picked tile
- [ ] 8.5 Street (no room scan): only rough pixels become cubes; decide look for walls and floor
- [ ] 8.6 Cubes follow world axes, not each object's orientation; decide whether to improve
- [ ] 8.7 Reconcile design.md and specs with the implementation, add the retire marker for `minecraft-room-world`, and re-run EditMode tests
