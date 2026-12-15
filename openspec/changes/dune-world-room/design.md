# Design

## Context

The Dune filter draws overlays on the real picture and read as a brown filter with scribbled lines; the user decided the approach is wrong and asked for a built 3D Arrakis world, like a Quest home environment, but tied to the real room because the headset is used walking and offline. Observed in the project: built-in render pipeline; Meta XR core 209 with `EnvironmentDepthManager` and the occlusion shaders (`OcclusionUnlit`, `OcclusionSurfaceLit`, hard or soft occlusion and a depth bias); MRUK 209 (`MRUKRoom`, anchors with labels FLOOR, CEILING, WALL_FACE, WINDOW_FRAME, DOOR_FRAME); the scene permission is already requested by Minecraft, Matrix and Dune; `DuneSietch` has its own copy of the depth helpers; a Minecraft filter already rebuilds the room from depth as cubes (a precedent for virtual geometry in the room).

## Goals / Non-Goals

**Goals:** a believable built Dune place in the real room, aligned so walking works, real things always visible, safe by rule, 66 fps.
**Non-Goals:** outdoor use, sun shadows on real objects, external art assets, changing the Dune filter.

## Decisions

**1. A sixth filter, not a mode of Dune.** `Dune World` is its own `FilterDefinition` (passthrough layer stays on, grade off or light, overlay prefab `DuneWorld`). Dune stays the outdoor and walking filter. Rejected: one filter with a mode switch (more state, and the two have nothing in common but the name).

**2. The world is real geometry in the scene, drawn opaque over the passthrough layer.** A root `DuneWorld` holds: room shell meshes, terrain, rock massifs, sky dome, a directional sun. Passthrough is the underlay; where the world does not draw, the real picture shows. Rejected: another overlay sphere with a raymarched world (cost and no parallax for walking).

**3. Cut-out of real things by depth, with a margin.** All world materials use `FloretWorldSurface` (own shader, own copy of the depth helpers like `DuneSietch`): for each pixel compare the real depth `zr` with the virtual surface's depth `zv`; the world is drawn when `zr > zv - margin` and fades to nothing when `zr < zv - margin - 0.15` (margin 0.25 m, soft). Walls at the real wall give `zr ~ zv` and stay drawn; a chair in front gives `zr << zv` and is cut out. Where the headset has no valid depth the world is drawn (distant things). Meta's occlusion shaders compare without such a margin and are for the reverse case (virtual objects hidden by real ones); we need a bias that makes coincident surfaces win. Rejected: Meta's `HARD_OCCLUSION` as is (z-fighting at the walls).

**4. Room shell from MRUK anchors.** On `MRUK.Instance.SceneLoadedEvent` (and when `GetCurrentRoom` changes) build one mesh per label: floor and ceiling from the plane rect and the room's floor polygon, walls from the wall anchors' plane rects. Openings (window and door frames) are passed to the wall material as a small array of rectangles in the wall's own coordinates; the fragment discards inside them, so the desert beyond shows. The shell is built once per room and cached; its materials use the sun and the procedural rock and sand. Rejected for v1: `EffectMesh` (generic, harder to cut openings and to give the cut-out shader).

**5. Terrain and outside.** A procedural height field around the room (`DuneHeight(x, z)`, pure function in `Floret.Core` with tests: zero within the flat area of the room, smooth, bounded, deterministic) built into a ring mesh of about 20 000 triangles (finer near, coarser far) up to 300 m; rock massifs as a few displaced low-poly meshes; sky dome with the panorama from the earlier relight work (sun disc and halo, haze, ridges), world-fixed. The flat area keeps the terrain at the tracked floor height under the room, so the virtual floor and the real floor are one.

**6. Light.** One directional sun, low (about 18 degrees), azimuth from the start yaw; materials shade by normal against it with a warm lit side and a cool-brown shade side, a height-based fog towards the haze colour, and rock detail from triplanar noise. No real-time shadows in v1 (cost on Quest); ambient occlusion baked into vertex colours of the shell corners and the terrain. Light shafts through window openings are a follow-up.

**7. Safety.** `DuneWorld` computes, every frame: (a) `inRoom` = a scanned room is loaded and `room.IsPositionInRoom(head)` is true; (b) head speed by position change with the low-pass and a pure `WorldFade` helper (inputs: inRoom, speed, toggle, previous opacity, dt; output 0..1; falls within 0.5 s when not in the room, to 40 % above 1.0 m/s, returns within 1.5 s; a toggle forces 0 at once), tested; (c) the controller toggle (left thumbstick click; mute stays on the right). Opacity multiplies the world's alpha in all materials through a global shader property. The notice uses `FilterToast` with the reason. A depth-validity check is not used for safety: the room test is what bounds where the world can exist.

**8. Sound and intro.** `SoundProfile.Dune`, the intro video and the music are reused unchanged for the sixth filter; the intro plays on entering. The world fades in after the intro (2 s).

**9. Performance.** Opaque forward shading, one directional light, no shadows, no post effects, terrain 20 000 triangles, shell under 200, massifs under 5 000, sky one dome. Levers in order if under 66 fps: terrain far ring halved, massifs dropped, triplanar noise octaves from three to two, fog computed per vertex, sky dome to a cheaper gradient. Measured from the `perf:` log lines.

**10. Tuning keys.** `worldMargin`, `worldFade`, `sunElev`, `sunYaw`, `worldRock`, `worldSand`, `worldFog`; tuned on device, then baked into the scene builder.

## Risks / Trade-offs

- **Room data quality:** scanned walls can be off by several centimetres or missing a piece; the margin (0.25 m) hides small errors, a missing wall piece shows the real wall (safe).
- **Edge of the cut-out:** depth is low resolution, so object edges against the world are soft and may shimmer; mitigated by the soft band and a slight dilation of the cut-out. This is the main visual risk and is checked first on the headset.
- **No sun shadows**: less drama than the films; accepted for v1, the baked occlusion and fog carry depth.
- **Room scan required**: without it the filter shows only the plain passthrough and a notice; stated, not hidden.
- **Terrain under a floor that is not level** (stairs, ramps): the flat area follows the tracked floor only; other levels are treated as out of room by MRUK's own room bounds.
- **Frame rate:** unknown until measured; the Dune filter was already near 40 fps with overlays, but this scene has no per-pixel multi-tap depth work beyond one sample per pixel.

## Open Questions

- Whether the ceiling should become open sky in a later version (the real ceiling lamps are cut out anyway).
- Whether windows and doors should keep a thin real-picture frame for safety (decided on the headset).
