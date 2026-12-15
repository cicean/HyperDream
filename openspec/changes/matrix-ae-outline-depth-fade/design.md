## Context

Matrix today: system passthrough through a green colour map (GreenRamp), edge rendering off, and an overlay sphere shader (HyperDreamMatrixRain) drawing surface rain from the headset depth, picture-based contour lines, stipple and tone dots. Depth edge lines (`_LineDepth`, `_LineCrease`) default to 0. Cuphead work showed: depth and camera FOV are smaller than the display, so anything driven by them shows a box unless faded at the border; the system edge rendering covers the whole view with no lag.

## Goals / Non-Goals

**Goals:**
- Dark-green-but-readable base with a glowing outline skeleton over the whole view.
- Rain stays on surfaces: no floating rain past object edges when turning; no visible depth-FOV box.
- Rain identity unchanged in the middle of surfaces.

**Non-Goals:**
- Drawing the base from the camera image, extra passes or blur, changes to people handling.

## Decisions

1. **System edge rendering as the main outline** (Matrix.asset `edgeRendering: 1`, bright green colour). Alternative: shader Find-Edges on the camera picture, rejected: camera FOV box and left-eye-only. FilterController already applies `edge`/`edgeR/G/B/A` tune keys.
2. **Milder base**: lower the shadow cut in the colour ramp / `shadowEv`, `baseDim` tuned so dark areas keep faint tone. Values are tuned on device.
3. **Contour glow in one pass**: sum a narrow and a wide-offset gradient (two `widthMul` calls of ContourLine, wide one weaker). Alternative: blur passes, rejected for GPU cost.
4. **Depth-edge fade**: multiply rain intensity (`inten`) and `_BaseDim` alpha by `(1 - edgeFade * edge)`, using the existing `edge` value (second difference of depth). New key `edgeFade` (default 0.8).
5. **Depth-border fade**: compute the depth uv in SurfaceAt (`duv`), take distance to its border, and fade rain, base dim and depth lines to 0 within a margin (`depthBorder`, default 0.08). Outside, the system dark-green base with edge lines remains, so there is no box.

## Risks / Trade-offs

- System edge ink thickness cannot be tuned live → pick colour/alpha on device; thickness stays system default.
- Fading rain at edges may thin the rain near objects → `edgeFade` is tunable; 0 restores the old look.
- Extra contour sample costs a little GPU → measure fps on device; drop the wide glow if below the current Matrix fps.

## Open Questions

- Preferred edge colour/alpha and glow strength: decided by looking on the headset.
