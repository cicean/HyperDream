# Tasks

Scope: the Dune filter only. Matrix, Terminator, Minecraft and Cuphead scripts, shaders and assets are not edited. The one edit to existing code is an additive read-only accessor on `PersonDetector` (task 5.1).

## 1. Ramp and filter shell (grade only)

- [x] 1.1 `DuneRamp` in `Floret.Core` (luminance 0..1 to near black-brown, deep brown, ochre, cream-gold, pale cream) with edit-mode tests: endpoints, monotone luminance, no channel above 1, blue never above red
- [x] 1.2 `FloretDuneRamp()` in `FloretRamp.cginc` with the "keep in sync" comment; verify by a test that samples both at five points and compares within 0.02 (or a documented manual check if the shader cannot be run in edit mode)
- [ ] 1.3 `RampKind.Arrakis`; periphery colour map built from `DuneRamp`; verify the passthrough shows the ramp when selected
- [x] 1.4 `Assets/Filters/Dune.asset` (`useRamp`, `systemPassthroughOnly`, `autoExposure`, `detectPeople`, no target boxes, no sound) and the fifth slot in `FilterController.filters` in the scene builder; verify with a regenerated scene that the switch button reaches Dune after Cuphead
- [x] 1.5 Edit-mode test: five-filter cycle HUD, Matrix, Minecraft, Cuphead, Dune, wrap to HUD (`FilterSelectionTests`)
- [x] 1.6 README filter list and CHANGELOG entry for the grade; verify the text matches the built filter name

## 2. Depth plumbing (Dune-owned)

- [ ] 2.1 `DuneSietch` component: enable `EnvironmentDepthManager` while Dune is active, request the scene permission if missing, release on disable; `_DepthOn` flag; limits from `MatrixDeviceProfile` (read only); verify by switching Dune to every other filter and back that the depth manager state is as the others expect
- [ ] 2.2 Notice while depth is not ready (permission, unsupported device, waiting), repeated until ready, with the grade still showing; verify by denying the permission once
- [ ] 2.3 `FloretDepthSurface.cginc`: surface point from the depth texture, normal from four taps, planarity, wide-ring coherence, 4.5 m range; verify with a debug view (normals as colour) captured on a plain wall, a corridor, a ceiling and a sofa

## 3. Shader: haze, carved sietch surfaces, lamp pools

- [ ] 3.1 `FloretDuneSietch` overlay shader skeleton: inside-out sphere under the centre eye, premultiplied alpha, depth state per pixel; verify the grade overlay (haze by distance, vignette, grain) shows over the passthrough with no visible frame
- [ ] 3.2 Orientation classes (ceiling, wall, floor), snapped tangent azimuth with hysteresis, world-fixed metric grids (`panelSize`); verify on device that the grid stays on the wall while walking along it
- [ ] 3.3 Coffered ceiling and wall panels as distance functions, with glyph rows and the analytic wedge glyph family; verify with a captured ceiling frame showing recessed panels and glyph rows
- [ ] 3.4 Relief shading from the height gradient and a fixed light direction (`relief`), recess dark and lit lip cream, carved layer never additive; verify in a capture that edges show one lit and one shaded side and that real brightness shows through
- [ ] 3.5 Weak-surface weight (planarity, coherence, grazing, range) so furniture, people and clutter keep the plain graded picture; verify with an armchair in front of a wall
- [ ] 3.6 Lamp pools from blurred picture luminance, `lampGain` power, faint slow flicker; verify with a one-lamp room that carvings near the lamp are bright and far ones fall into shadow
- [ ] 3.7 CHANGELOG lines for the sietch surfaces and the new tune keys (`panelSize`, `relief`, `lampGain`, `haze`, `grain`, `vignette`, `hueKeep`)

## 4. Wind sand and indoor dust

- [x] 4.1 Pure `WindDirection` helper in `Floret.Core` (stable world azimuth from the start yaw) with edit-mode tests: unit horizontal vector, perpendicular to the starting view, independent of later head turns. The outside gate is spatial only (wide tap ring plus picture brightness) in the shader, see design decision 6; there is no per-pixel time filter
- [ ] 4.2 Outside sand in the shader: three shells, world-fixed wind, streaks stretched along the wind, near large and fast, far fine and faint, drifting haze curtain (`windSpeed`, `windYaw`, `sandDensity`); verify through a window that streaks flow in one direction and keep their world direction when the head turns
- [ ] 4.3 Indoor dust: sparse 3D-hash motes marched to the surface depth, `dustDensity`; verify in a closed room that no streaks cross the walls and only a few slow motes drift
- [ ] 4.4 Gate stress test on device: a black TV, a mirror, a glass table and a dark window; record whether any streak appears indoors and adjust the smoothing or the brightness hint until none does
- [ ] 4.5 CHANGELOG lines for sand and dust and the new keys

## 5. Costume on people

- [ ] 5.1 Additive read-only snapshot accessor on `PersonDetector` (id, view rectangle, `HasFace` and box-relative `Face`, contour points, mask); verify the Terminator and Matrix behaviour is unchanged (existing tests pass, no new calls on their paths)
- [x] 5.2 Pure `ChainSim` helper in `Floret.Core` (damped spring chain, anchor in, node positions out, response time as a parameter) with edit-mode tests: settles at rest under gravity, follows a moving anchor with a lag near the response time, never explodes for a large time step
- [ ] 5.3 Head from the person's box (`FaceRegion.FromPersonBox` via `CopyTargets`) for the hood; face found or not from the pose model run on the person's crop at most once per second per person, anchor stored in box coordinates; measure the added time and record it; verify the veil appears only on a person facing the wearer and stays on the face while the person walks
- [ ] 5.4 `DuneCostume`: chain veil (five chains plus three strands) from the face anchor using `ChainSim`, drawn with `LineMesh` strips and bead quads; verify the eyes stay uncovered and the chains sway when the person turns
- [ ] 5.5 Hood: procedural cloth shape on a quad at the head box, with the mask-top fallback when no face was found; verify on a person facing and turned away that the hood stays on the head and no veil appears without a face
- [ ] 5.6 Gold contour trim with the diamond motif along the spring-damped contour and the hood edge; verify a still person's line stays steady for 3 seconds (no visible jitter)
- [ ] 5.7 Faint linen texture inside the soft mask edge (`linen`, default 0.2) with a zero setting that draws nothing; verify the other costume parts are unaffected at 0
- [ ] 5.8 CHANGELOG lines for the costume and its keys (`linen`, `veilSway`, `trim`)

## 6. Entering and wiring

- [ ] 6.1 Entering reveal (about 2.5 s): haze and sand first, carved panels outward from the nearest surfaces, costume about 1 s later; verify by switching in that there is no hard cut
- [ ] 6.2 Scene builder: overlay prefab with `DuneSietch` and `DuneCostume`, material, tuning keys registered with `LiveTuning`; verify a regenerated scene has the Dune slot and its overlay and that tune.json changes reach the shader
- [ ] 6.3 Edit-mode test suite run (ramp, gate, wind, chain, five-filter cycle); verify all pass and the count is recorded in the commit message

## 6b. Intro and sound

- [ ] 6b.1 `Floret/DuneIntro` shader and `DuneIntro` component: worm burst (about 2 s) then title card (about 2 s) with configurable text, full-field with no visible frame, once per switch, `Skip()` on the switch button, key `intro` (0 disables); verify by switching in that the intro plays, ends in the reveal and does not replay until the next switch
- [ ] 6b.2 `DuneSietch` starts its reveal after the intro; verify no hard cut at either boundary
- [ ] 6b.3 Supplied intro: `Assets/Video/DuneIntro.mp4` over the whole field of view with its soundtrack `Assets/Audio/DuneIntro.wav` as the entry sound; procedural intro and `SoundSynth.DuneEntry` as fallbacks; verify the build runs with and without the files and that the video plays on the headset
- [ ] 6b.4 `SoundSynth.DuneMusic` (drone plus chant-like vocal pad, loop-safe) and `SoundProfile.Dune`, played by `FilterAudio` with the existing mute; edit-mode tests for the synth (valid samples, loop seam, entry length)
- [ ] 6b.5 CHANGELOG and README lines for the intro, sound and the `intro` key

## 7. Verify on device

- [ ] 7.1 A cycles through five filters; Dune shows the ochre grade over the whole view with no frame and no unfiltered strip when the head turns quickly
- [ ] 7.2 Carved ceilings and walls readable as relief in a lit room and a one-lamp room; furniture and people keep the plain look
- [ ] 7.3 Sand outside and dust inside as specified, including the gate stress cases from 4.4
- [ ] 7.4 Costume on one person and on two people: hood, veil, trim, with a still person and a walking one; record keep or drop for the linen layer from footage
- [ ] 7.5 Frame rate at least 66 fps in every 4 s window over 30 s with a person in view; if not, apply the levers in the design risks in order and re-measure
- [ ] 7.6 Tune from screen captures (grade stops, relief, lamp gain, wind, trim), bake the values into the scene builder, and hand over for the wearer's manual test; record feedback

## 8. Follow-ups (not in this change)

- Desert wind layer on top of the Dune music
- Flared sleeves and hem outside the mask, if the first costume holds
- Shared depth-surface include for Matrix and Dune
- Giedi Prime (infrared black and white) and Blade Runner orange fog as further looks
