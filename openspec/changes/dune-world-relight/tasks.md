# Tasks

Scope: the Dune filter only. Matrix, Terminator, Minecraft and Cuphead files are not edited. Builds on `dune-arrakis-filter` (shader, `DuneSietch`).

## 1. Pure helpers

- [x] 1.1 `SunDirection` in `Floret.Core` (world azimuth from start yaw plus offset, elevation parameter) with edit-mode tests: unit length, elevation respected, independent of later head turns
- [x] 1.2 `WalkingStrength` in `Floret.Core` (speed, previous strength, dt to strength 0..1 with the attack and release times of the design) with tests: rises above 0.8 m/s, falls below 0.4 m/s, bounded 0..1, no jump on a long frame

## 2. Baseline

- [x] 2.1 Record the Dune filter frame rate on the headset before any change (30 s walking in a room with a person in view, `perf:` log lines) in the change notes; verify the figure is written down
  - Baseline (2026-12-11, the build with the intro video, wearer in a room, `perf:` log lines every 4 s): 39 to 50 of 72 fps (50, 41, 42, 39 on four consecutive lines; 33 and 30 in an earlier run), frame age 31 to 61 ms. Not a 30 s walk with a person in view: a standing room view only, so the real baseline for 6.1 is to be re-measured the same way as the final figure.

## 3. Relight and shadows

- [ ] 3.1 `Relight` in the shader: sun term from the depth normal, gold lit and brown shade, brightness floor 55 %, premultiplied; `DuneSietch` sets `_SunDir` from `SunDirection`; verify on the headset that a wall toward the sun is gold and a wall away is shaded, and that turning the head does not move the lit side
- [ ] 3.2 Screen-space shadows (6 to 8 taps, 1.5 m range, soft edge), floor and wall classes; verify a chair shadows the floor along the sun direction and measure the frame cost
- [ ] 3.3 Tune keys `sunElev`, `sunYaw`, `sunGain`, `shadeFloor`, `shadow` registered with `LiveTuning`

## 4. Floor, rim, sky

- [ ] 4.1 Floor class, sand tint, procedural ripples, step and curb edge line (`sandFloor`); verify on a floor with a step or doorsill that the edge is outlined and the floor reads as sand
- [ ] 4.2 Rim light on near non-planar surfaces (`rim`); verify a person and a chair keep a warm outline from 1 to 4 m and in walking mode
- [ ] 4.3 Arrakis sky panorama and its gate (above horizon, depth invalid, bright), 30 % picture detail kept (`sky`); verify through a window that the sky is replaced and fixed in the world, and that a building or car below or at the horizon is not
- [ ] 4.4 Safety check on device: a pole, a person, a glass door and a dark doorway, each identifiable; record the result

## 5. Walking mode

- [ ] 5.1 `DuneSietch` head speed (position change over 0.2 s, low-pass), `_Walk` property, decoration scaled by `1 - 0.6 * _Walk`, relight, floor edge and rim unchanged (`walk` key); verify by walking a corridor that carving fades and the floor edge and rim stay, and that decoration returns after stopping

## 6. Performance and docs

- [ ] 6.1 Frame rate with all layers at least 66 fps in each 4 s window over 30 s; if not, apply the levers in the design in order and re-measure, recording each step
- [ ] 6.2 Edit-mode test run (all suites), count recorded in the commit message
- [ ] 6.3 CHANGELOG and README lines for the relight, shadows, floor, rim, sky, walking mode and the new keys
- [ ] 6.4 Tune from headset captures and walking (sun, shade floor, rim, sky), bake values into the scene builder, hand over for the wearer's walking test; record feedback

## 7. Follow-ups (not in this change)

- Switch-in intro videos for Matrix and Terminator, same pattern as the Dune intro
- MRUK room data for walls and openings instead of depth alone
- Giedi Prime and other looks
