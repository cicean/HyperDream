# Design

## Context

`DuneSietch` already reads the environment depth (`DepthAt`, `SurfaceAt` with hole fill), computes the surface point P, a normal from four taps, a planarity weight and an outside gate (wide tap ring plus picture brightness), and draws haze, carved relief, dust and sand with premultiplied alpha (`Blend One OneMinusSrcAlpha`) on a head-position-following inside-out sphere. The grade comes from the system passthrough colour map. On the headset the Dune filter runs near 40 of 72 fps (measured in the log during the intro work), so cost is a first-class constraint.

The user rejected a virtual desert replacing the room (the headset is worn offline, outdoors, while walking) and asked for the real world to stay, with roads and walls readable. This design therefore adds light and a sky, and nothing opaque below the horizon.

## Goals / Non-Goals

**Goals:** a Dune feeling from light (sun, shade, shadows), a floor that reads as sand yet shows edges, near objects that cannot disappear, an Arrakis sky, a walking mode, all within the frame budget.
**Non-Goals:** virtual environment, MRUK room mesh, textures or meshes from outside, shadows from real lights, other filters' intro videos.

## Decisions

**1. Relight in the existing overlay shader, premultiplied.** Lit side: additive gold (alpha 0, rgb positive). Shaded side: brown with alpha (darkens). Both bounded by the floor: the shade alpha is capped so the result is at least 0.55 of the picture (see `Relight`). The existing `Over` helper composes layers. Rejected: a second shader pass or a post effect on the passthrough, which the app cannot read as a full-field image (see the build notes: only the left camera picture is readable).

**2. One world-fixed sun.** Direction from the start yaw, elevation about 18 degrees (tune `sunElev`, `sunYaw`), computed by a pure `SunDirection` helper in `Floret.Core` with tests (unit length, elevation respected, independent of later head turns, like `WindDirection`). Diffuse term `max(N.L, 0)` with a wrap so the shade is not black; gold for lit, brown for shade.

**3. Screen-space shadows from depth.** From P march 6 to 8 steps toward the sun in view space, comparing the stored depth at the projected tap with the ray depth; a hit within a thickness band darkens, with a soft edge from the step count. Cheap enough only with few taps and a half-resolution trick is not available in this overlay, so the levers are: fewer steps, shorter range (about 1.5 m), shadows only on floor and wall classes. Rejected: shadow maps (no scene geometry).

**4. Floor as sand.** Class from N.y above 0.8 and P below head height by more than 1 m. Sand tint multiplies the picture slightly; ripples are a cheap procedural normal (two directional noises along the wind) feeding the same sun. Edge line: depth second difference over four taps (a step or curb gives a large value) drawn as a bright cream line, strength independent of walking mode.

**5. Rim light on near, non-planar surfaces.** Within 4 m and with planarity below the weak cut (the existing roughness measure), rim = depth gradient magnitude (outline) plus a Fresnel term `(1 - N.V)^3`; warm colour, additive. Full strength at all times and not reduced by walking mode.

**6. Sky replacement.** Gate: world view direction y above 0.03, depth invalid across the wide ring (the existing outside gate), and scene brightness above a threshold. Output: panorama function of the world direction (huge low sun disc with halo, haze band at the horizon, two ridge layers from 1D noise on azimuth, a rock massif silhouette), blended in with `1 - keep` weight where `keep` (30 %) holds the picture's own detail through a multiply with the picture's luminance. Smooth blend widths avoid a visible seam at the gate edge. Below the horizon nothing is replaced, so a road, a car or a building at distance stays as photographed.

**7. Walking mode.** `DuneSietch` derives the head speed from position changes over 0.2 s (low-pass), through a pure `WalkingStrength` helper (inputs: speed, previous strength, dt; output 0..1; attack 0.5 s above 0.8 m/s, release 1.5 s below 0.4 m/s), with tests. The shader property `_Walk` scales the decoration layers by `1 - 0.6 * _Walk`; relight, floor edge and rim ignore it.

**8. Performance.** Order of levers if below 66 fps: (1) shadow steps 8 to 4, (2) drop the shadow on walls, (3) halve sand shells (existing), (4) drop the carving ring taps to two, (5) disable the sky blend noise. Measured in the headset log (`perf:` lines), 30 s per setting. Baseline recorded first, since the filter is already at about 40 fps.

**9. Tuning.** New keys: `sunElev`, `sunYaw`, `sunGain`, `shadeFloor`, `shadow`, `sandFloor`, `rim`, `sky`, `walk` (0 disables walking mode). Baked into the scene builder after tuning on the headset.

## Risks / Trade-offs

- Frame rate: already low; the shadow march is the largest new cost. Mitigation: levers above, measure before and after.
- Sky detection by brightness can take a bright facade above the horizon for sky: keep 30 % of picture detail and blend softly; the depth-invalid and above-horizon gates limit it.
- Outdoors beyond depth range there is no geometry: relight and shadows apply to what depth sees (about 4.5 m), the rest keeps the plain picture. Stated, not hidden.
- Depth noise makes normals shimmer: the existing 4-tap normal and hole fill, plus a temporal blend of the sun term if shimmer shows on the headset.
- Walking speed from head pose includes nodding; the low-pass and the thresholds are tuned on device.

## Open Questions

- Sun elevation and colour values (tuned from headset captures).
- Whether MRUK room data should later replace depth for walls (follow-up).
