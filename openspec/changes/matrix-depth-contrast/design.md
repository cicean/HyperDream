## Context

The Matrix filter (`HyperDreamMatrixRain.shader`, driven by `MatrixRain.cs`) is drawn on the inside of a 2 m sphere that follows the head position. It is composited with premultiplied alpha over the green-graded passthrough. Each pixel finds its surface point `P` from Meta environment depth, and lays world-fixed code on that surface with `CodeLayer`. It adds contour lines from the camera picture, a camera-brightness stipple, and floating specks.

A headset recording on master (`4978bd4`) and the two user references (`426d056e…mp4` corridor, `Recording 2026-12-07 143101.mp4` film corridor) show these differences:

| Seen on headset | Reference | Cause in code |
|---|---|---|
| Even, full covering of code, so it looks flat | Sparse bright strands on black | `CodeLayer` drops only about 7% of columns (`hc > 0.93`); the base is never darkened (alpha only from code brightness) |
| Near and far look alike | Far is fine and dark, near is bold | `range` dims to 60% only; there is no fog on lines and stipple |
| Swirl rings on the sofa and floor | Clean streaks | No pixel-footprint fade on glyph rows at grazing angles; `px` uses `max(ndv, 0.25)` and ignores the anisotropy |
| Hard round green specks | Soft bokeh | `Specks` draws solid discs, `smoothstep(0.3, 1.0)` |
| Black disc at the ceiling and floor | — | `frag`: `fade = saturate((2.2 - abs(tanPitch)) / 0.8)` |
| Large glyphs in a band at the bottom edge | — | Unknown. Possibly the depth is missing or clamped at under 0.2 m |

## Goals / Non-Goals

**Goals:**
- Depth that reads from contrast and distance, as in the references.
- Full-sphere coverage with no pole artefacts.
- No moiré on grazing surfaces.
- Soft specks.
- Every new look parameter tunable live through `tune.json`, then baked in.

**Non-Goals:**
- Changing the code-flow direction rules, the people and silhouette handling, or the entering effect.
- Other filters.
- True optical depth of field: specks fake it, and surfaces stay sharp.
- Reconciling or archiving `matrix-surface-rain`, which is a separate decision.

## Decisions

1. **Remove the pitch fade; move the pole-sensitive lookups to direction space.**
   - `ScenePoint(yaw01, tanPitch)` already turns the pair back into a direction. It is singular only where `length(d.xz)` is 0. Contour lines and scene brightness will take the view direction `d` directly.
   - The stipple grid is laid in yaw by tan(pitch). Its columns converge to a pinwheel at the poles and its rows shrink in angle. It moves to a cube-face direction grid (the dominant axis picks the face, and cells are uniform on that face), so the cell size stays roughly even in every direction.
   - Rejected alternative: keep yaw/tan and only clamp near the poles. The pinwheel would remain.
   - The person silhouette boxes stay in yaw/tan. People are not found at the zenith, and the boxes already skip outside their bounds.

2. **Contrast through column gaps, a brightness spread, and base dimming.**
   - Raise the share of dark columns to a tunable `gapShare` (target around 0.5–0.6).
   - Widen the per-column gain curve with a tunable exponent, so a few columns are bright and many are dim.
   - Add `baseDim`: a minimum alpha with black colour where depth hits a surface, which darkens the passthrough between strands. It is capped well below 1, so the room stays recognisable as the spec requires.
   - Rejected alternative: lowering `_Cover`. That dims the code as well, not just the base.

3. **Distance fog.** A `fog(dist) = 1 - smoothstep(fogNear, fogFar, dist)` term, mixed to a floor `fogMin`, multiplies the code, depth lines, stipple and contour lines. Code also loses saturation towards `_Color` darkened with distance. A soft glow on heads within about 1.5 m comes from a wider glyph falloff on head cells. These all reuse `dist` from `SurfaceLook`, so they need no extra taps.

4. **Anti-aliasing by screen footprint.**
   - Work out the glyph cell's screen size along both screen axes from `fwidth(colF)` and `fwidth(rowF)`.
   - Where the smaller size is below about 3 px, fade the glyph term towards its mean value (a dim tone) with `smoothstep`.
   - This replaces the isotropic `px` estimate, which misses grazing floors.
   - It uses derivatives only, so it adds no texture taps. Depth noise that makes `P` wobble is reduced by using the smoothed `DepthAt` for `P` (already the case) and by the fade itself.

5. **Bokeh specks.** Specks become a Gaussian-like falloff with a faint glyph inside. The radius and softness grow as the slice distance falls, and brightness drops as the radius grows (energy roughly kept). The existing `_Specks` density stays.

6. **Bottom band.**
   - First diagnose on the headset with a debug colour for "depth missing or clamped" pixels.
   - If the band is the headset front or the desk under 0.2 m, code there fades out with the near clamp instead of drawing large cells.

7. **Tunables.** Add these new `tune.json` keys to `MatrixRain.Tunables` and as shader properties:
   - `gapShare`
   - `colSpread`
   - `baseDim`
   - `fogNear`
   - `fogFar`
   - `fogMin`
   - `nearGlow`
   - `aaPx`
   - `speckSoft`

   The tuned values are baked into `HyperDreamSceneBuilder`.

## Risks / Trade-offs

- [Too dark: the room is hard to walk in] → `baseDim` is capped below 1, and the spec scenario checks that the furniture is recognisable. Tune on the headset.
- [Fog hides useful far structure] → `fogMin` keeps a floor, and lines get a higher floor than code.
- [The cube-face stipple shows seams at face borders] → the stipple is fine and dim, and a small blend across borders hides it. If it is still visible, use an octahedral mapping.
- [Performance: 66 fps target] → the new terms are arithmetic or derivatives only. Measure with the debug readout. If short, drop the fine parallax layer first.
- [`matrix-surface-rain` targets the same `matrix-filter` capability] → these requirements are additive. Reconcile when either change is archived.

## Migration Plan

This is a shader and tunable change only. Roll back by reverting the commit or restoring the previous material values. The accepted Terminator fallback APK is unaffected.

## Open Questions

- What causes the bottom band (Decision 6)? Diagnose on the headset first.
- Should the strands on walls be vertical everywhere (film) or rows along the wall (CG corridor)? This change keeps today's vertical rule. The user can decide after a test build.
