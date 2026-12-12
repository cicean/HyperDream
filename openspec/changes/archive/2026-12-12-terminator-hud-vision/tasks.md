# Tasks

**Archive disposition:** Outstanding work was transferred to `../../terminator-follow-up/tasks.md`. The unchecked boxes below remain unverified; transfer is not completion.

## 1. Look (terminator-vision: red monochrome)

- [x] 1.1 Add a pure ramp function (`RedRamp`) in `HyperDream.Core` with edit-mode tests: black at 0, pink-white at 1, monotonic brightness
- [x] 1.2 Add shader `HyperDream/FilterTerminator` (luminance, contrast, ramp) and a material; make the HUD filter use it
1.3 is consolidated into 3b.4: verify the current `SetColorMap` path on the headset before proposing any further ramp changes.

## 2. HUD model (terminator-vision: refreshing data, pages)

- [x] 2.1 Add `TerminatorHudModel` in `HyperDream.Core`: number rows (6/3/2 digits), page script, typewriter reveal, criteria per id; edit-mode tests for row format, row changes over time, stable criteria per id, page cycling
- [x] 2.2 Add `TerminatorHud` component that renders the model with pooled shadowed text meshes, compass rose and grid reticle
- [x] 2.3 Rebuild the HUD overlay prefab without frame, brackets and panels; verify on device that pages change, numbers refresh and text is readable

## 3. Person targeting

- [x] 3.1 Change `TargetBox` to a cream box with corner ticks and the criteria table from the model
- [x] 3.2 Add shader `HyperDream/ZoomCrop` and the zoom box on the head region using the left camera texture; hide it when no texture
3.3 retired in wearer review: the later scan presentation supersedes this legacy box/zoom check. Not verified or counted as passed.

## 3b. Full-field filter and adaptive exposure (from on-device recordings)

- [x] 3b.1 `RedRamp.Tone` takes an exposure gain; add `ExposureGain(mean, target, min, max)` with edit-mode tests
- [x] 3b.2 Add `AutoExposure` (16x16 downsample, async readback, smoothed gain) and have `FilterController` rebuild the colour map when the gain moves
- [x] 3b.3 Add `systemPassthroughOnly` to `FilterDefinition`; `CameraFrameDisplay.SetFeedHidden`; HUD filter uses it
- [ ] 3b.4 Verify on device: whole view red while turning the head, no colour step or darker rectangle at the feed edge, lights on and off both look right. Develop a correction only if this fails.

## 4. Verify and compare

- [x] 4.1 Run edit-mode tests and a Quest build with no errors
- [ ] 4.2 Reuse the moving cast from `improve-object-outline-fidelity`; record a separate HUD review of the red look, lack of border, data blocks, compass and grid against the reference clip.
- [ ] 4.3 Check the debug readout stays at or above 66 fps for 30 seconds with a person in view
- [x] 4.4 Wearer feedback received: the scan line looks abstract instead of following the object's edge. Follow-up: `improve-object-outline-fidelity`. This closes the handoff only, not HUD acceptance.
