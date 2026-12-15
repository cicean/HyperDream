# Tasks

Scope: new filter and files only. Dune, Matrix, Terminator, Minecraft and Cuphead are not edited; the scene builder and `FilterController` gain a sixth slot. The uncommitted shader edits of the superseded `dune-world-relight` are not part of this change.

## 1. Pure helpers

- [x] 1.1 `DuneHeight(x, z)` height field in `Floret.Core` (flat within a radius, smooth rise to dunes, bounded, deterministic) with edit-mode tests: flat area exactly zero, continuity, bounded, deterministic
- [x] 1.2 `WorldFade` in `Floret.Core` (inRoom, speed, toggle, previous opacity, dt to opacity 0..1: 0.5 s fall when not in the room, 40 % above 1.0 m/s, 1.5 s return, toggle forces 0) with tests
- [x] 1.3 Opening-rectangle helper (point in a rectangle list in wall coordinates) with tests, used to prepare the window and door cut-outs

## 2. Room and safety

- [x] 2.1 `DuneWorld` component: scene permission and MRUK room acquisition (load, change), `inRoom` from `IsPositionInRoom` of the head, notices through `FilterToast` for no scanned room, outside the room and permission missing, repeated until resolved; verify on the headset by selecting the filter in a scanned room and outside it
- [ ] 2.2 Head speed, `WorldFade`, the global opacity property and the toggle button (left thumbstick click); verify the world disappears in one frame on the button and fades when hurrying

## 3. World drawing

- [x] 3.1 `FloretWorldSurface` shader: sun shading, fog, triplanar rock and sand, depth cut-out with margin and soft band, global opacity, opening rectangles; verify on the headset first with a plain test shell that a chair and a hand in front of a wall are cut out and the wall itself stays drawn
- [x] 3.2 Room shell from the anchors (floor, ceiling, walls, with openings), built once per room, cached; verify the virtual walls sit on the real ones (walk up to a wall)
- [x] 3.3 Terrain ring around the room from `DuneHeight`, rock massifs and the sky dome, world-fixed sun from the start yaw; verify the desert is visible through a window opening and stays fixed as the head turns
- [ ] 3.4 Baked corner and height occlusion into the vertex colours; verify depth reads in a capture

## 4. Filter and wiring

- [x] 4.1 Sixth `FilterDefinition` `Dune World` (passthrough underlay, no grade or a light one, overlay prefab, `SoundProfile.Dune`, the intro clip), `FilterController` list of six, scene builder creates the prefab and materials; verify with a regenerated scene that the cycle reaches Dune World after Dune and wraps
- [x] 4.2 Edit-mode test: six-filter cycle, wrap to the first (`FilterSelectionTests`)
- [ ] 4.3 Entering: intro then a 2 s fade of the world; verify no hard cut

## 5. Verify and tune on the headset

- [ ] 5.1 Safety walk: a chair, a person, a doorway, a glass door and the room's far corner, each visible or reachable as in the real room; record the result
- [ ] 5.2 Frame rate at least 66 fps in each 4 s window over 30 s walking in the room; apply the levers in the design in order if not, and re-measure
- [ ] 5.3 Tune from captures (sun, rock and sand colour, fog, margin), bake the values into the scene builder, hand over for the wearer's walk; record feedback
- [ ] 5.4 Edit-mode run of all suites, count recorded in the commit message; CHANGELOG and README lines for Dune World and its keys

## 5b. Furniture skin (decided with the owner: brutalist sandstone, real furniture stays in place)

- [ ] 5b.1 Mask real-furniture pixels from the MRUK furniture anchors (table, couch, bed, storage), using the depth already sampled; edges follow the real silhouette
- [ ] 5b.2 Brutalist sandstone skin on those pixels (world-space triplanar rough stone, chamfered-slab read, outward grow of a few centimetres at most so the real edge stays inside); verify on the headset that a table and a couch still read at their real size
- [ ] 5b.3 Sand drift piled against the base of each skinned piece; verify the floor contact reads
- [ ] 5b.4 Unlabelled small objects stay real; verify a cup and a laptop on a skinned table are still visible

## 6. Follow-ups (not in this change)

- Light shafts through window openings; sun shadows on the real room; open-sky ceiling
- Outdoor-safe mode; switch-in intro videos for Matrix and Terminator

## Status at the pause (2026-12-12)

- Ticked: logic and tests (154/154), room acquisition, shader cut-out, shell, terrain and sky, sixth filter. Seen on the headset in a scanned room: walls, floor and ceiling sit on the real ones, windows and doors show the desert, people and objects are cut out.
- Not done: 2.2 (head speed, thumbstick toggle, leave-room fade not walked), 3.4, 4.3 (fade looked at only by capture), 5.1 safety walk, 5.3 tuning, 5b.* furniture skin is a prototype (works on cabinets, missed the kitchen island, skin costs about 13 fps).
- Frame rate: 64 to 68 fps without the skin after turning detection off, a smaller eye buffer (0.75) and foveation; about 50 fps with the skin.
- Owner verdict: the built world reads as fake (procedural noise surfaces, no baked light). Next direction if resumed: real assets (a desert panorama for the sky, PBR rock and sand sets, baked light) rather than more noise tuning.
