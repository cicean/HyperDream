## 1. Full-sphere coverage

- [x] 1.1 Remove the pitch `fade` in `frag` of `HyperDreamMatrixRain.shader`
- [x] 1.2 Pass the view direction `d` to the contour-line and scene-brightness lookups instead of yaw/tan(pitch), so they are defined at the zenith and the nadir
- [x] 1.3 Move the stipple grid to a cube-face direction grid with a small blend across face borders

## 2. Contrast

- [x] 2.1 `gapShare` and `colSpread`: tunable share of dark columns and spread of the per-column brightness in `CodeLayer`
- [x] 2.2 `baseDim`: dim the passthrough between strands where depth hits a surface (black colour, capped alpha)

## 3. Distance depth

- [x] 3.1 `fogNear`, `fogFar` and `fogMin`: distance fog on code, depth lines, stipple and contour lines, plus desaturation with distance
- [x] 3.2 `nearGlow`: soft glow on stream heads within about 1.5 m

## 4. Anti-aliasing and specks

- [x] 4.1 `aaPx`: fade glyphs to a dim tone where the cell's screen size (from `fwidth` along both axes) is under about 3 px, replacing the isotropic `px` estimate
- [x] 4.2 `speckSoft`: specks become soft bokeh whose size and softness follow distance, with brightness compensated

## 5. Bottom band

- [ ] 5.1 Diagnose the band of large glyphs at the bottom of the view on the headset (debug colour for missing or clamped depth)
- [ ] 5.2 Fix it according to the diagnosis (fade code at the near clamp, or whatever the diagnosis shows)

## 6. Tunables and build

- [x] 6.1 Add the new keys to `MatrixRain.Tunables` and as shader properties; update the shader and class comments
- [x] 6.2 Unity import without errors; EditMode tests pass
- [x] 6.3 Build and install; switch to Matrix with `tune.json` `{"filter":1}`

## 7. Headset verification

- [ ] 7.1 Ceiling and floor: no black disc and no pinwheel when looking straight up or down
- [ ] 7.2 Plain wall: dark gaps between strands with clearly different brightness; the room is still recognisable
- [ ] 7.3 Long room: the far end is darker and finer; near code is brightest
- [ ] 7.4 Sofa and floor: no swirl or ring moiré
- [ ] 7.5 Specks are soft blurs with no hard edge
- [ ] 7.6 66 fps for 30 seconds (debug readout)
- [ ] 7.7 Tune on the headset, bake the values into `HyperDreamSceneBuilder`, and record the result in `docs/test-notes.md`
