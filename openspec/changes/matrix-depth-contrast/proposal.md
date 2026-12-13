## Why

On the headset the Matrix filter reads as flat wallpaper. Code covers every surface at the same density and brightness, so near and far look alike. Grazing surfaces such as the sofa and floor show swirl moiré, and the floating specks are hard green discs. Looking up at the ceiling or down at the floor shows a round black hole. The user compared this with two references and asked for more depth and volume, and for the holes to go:

- `426d056e…mp4`: CG code corridor.
- `Recording 2026-12-07 143101.mp4`: the original film corridor.

In both references the depth comes from contrast:

- The base is black and the code is sparse, bright strands.
- Near code is bold and bright. Far code is fine, dim and fades into black.
- Floating specks are soft and blurred.

## What Changes

- Remove the pitch fade at the poles (`fade` in the shader's `frag`). Floor and ceiling carry code, lines and stipple like every other surface. The yaw/tan(pitch) grids that the stipple, contour and silhouette lookups still use must not tear or stretch near the poles.
- Contrast hierarchy: far more dark gaps between columns, a wider brightness spread per column, and a darker base between strands. The real view stays visible but recedes.
- Distance depth: fog that dims code and lines towards black with distance, and code that gets finer and less saturated with distance. Near code is bolder, with a soft glow on near heads.
- Anti-aliasing on grazing surfaces: code fades out or widens where a glyph cell is shorter than a few pixels along either screen axis, which removes the swirl moiré.
- Soft specks: floating specks become blurred glyph-like bokeh, sized by distance from the focus, instead of solid discs.
- Investigate the band of large glyphs at the bottom of the view, close to the wearer, and fix it if it is a depth artefact.
- New `tune.json` keys for the new parameters. The values found on the headset are baked into the scene builder.

## Capabilities

### New Capabilities
- `matrix-filter`: adds requirements for full-sphere coverage, depth through contrast and distance fog, anti-aliased code on grazing surfaces, and soft specks. There is no main spec yet. The unarchived change `matrix-surface-rain` targets the same capability, and the two must be reconciled when either is archived.

### Modified Capabilities
- None. `openspec/specs/` holds no main specs.

## Impact

- `Assets/Shaders/HyperDreamMatrixRain.shader`: `frag`, `SurfaceLook`, `CodeLayer`, `Specks`, and the stipple, contour and silhouette lookups near the poles.
- `Assets/Scripts/MatrixRain.cs`: new tunables.
- `Assets/Editor/HyperDreamSceneBuilder.cs`: baked defaults.
- The Matrix filter only. HUD/Terminator, Minecraft, Cuphead and the other filters are untouched.
- Performance: the 66 fps target must hold, and more taps are needed only for the anti-aliasing.
