# Tasks

**Archive disposition:** Outstanding work was transferred to `../../terminator-follow-up/tasks.md` and `../../improve-object-outline-fidelity/tasks.md`. The unchecked boxes below remain unverified; transfer is not completion.

## 1. Detector: objects with classes

- [x] 1.1 Detector outputs a second, object-only result (all classes except person and animals) with class id; classes are carried by index through a second `DetectionTracker` (no change to `TrackedBox`)
- [x] 1.2 Route person tracks to `TargetBox`, other classes to a new object list exposed by `PersonDetector`

## 2. Scan logic (pure, in `HyperDream.Core`)

- [x] 2.1 `GazeScan` (first version: gaze dwell on one object); superseded by 2.3, remove or reduce once 2.3 lands
- [x] 2.2 `ObjectNames`: class → clip-style name, stable `MODEL` number and table values per track id; tests
- [x] 2.3 `ScanQueue`: nearest-to-view-centre first, then nearest unscanned object, one at a time, ~2 s per object, 6 s cooldown, max 6 per pass, abandon on track loss 0.5 s, idle when empty; edit-mode tests (order, cooldown, loss, new object, empty)

## 3. Outline (Tier A: image contour)

- [x] 3.1 Shader `HyperDream/ObjectOutline`: blur + Sobel on the box crop, inside-ellipse mask, solid/dashed by edge strength, radial draw-on, fade
- [x] 3.2 `ObjectHighlight` component: places the outline quad on the scanned object in room space with follow/lead smoothing; hides when no camera texture (first version, driven by `GazeScan`)
- [x] 3.3 Re-drive `ObjectHighlight` from `ScanQueue`; outline timeline: traced over 0.8 s with a bright pen point, hold 0.35 s, fade 0.25 s (slowed from the clip so the drawing can be seen)
- [ ] 3.4 Check two overlapping household props: visible edges stay solid and hidden edges appear dashed. Develop environment-depth support only if the current silhouette-based presentation fails this check.
- [ ] 3.5 Use the `improve-object-outline-fidelity` cast to verify scan order, progressive reveal, fade and frame rate on a row of objects; score edge fit in the new change.

3.6 retired as superseded: segmentation masks already feed the contour renderer. The original shader-specific path is not a remaining deliverable.

## 4. Scan text

- [x] 4.1 Label `VISUAL: MODEL <n> <NAME>` under the outline, `ANALYSIS: MATCH:` table at the right, `SCAN LEVEL` counter, `ASSESS: SUITABLE`; sequence timing; page text dims while scanned
- [x] 4.2 Edit-mode test for the sequence order and timing (first version)
- [x] 4.3 Rework `ObjectScan` timing to the per-object beat (counter 0 s, `VISUAL:` 0.1 s, outline 0.2 s (trace 0.8 s), table 1.0 s, assess 1.7 s, hop 2.4 s); update the test (previous table is cleared at the hop, not held)

## 5. Typing sound

- [x] 5.1 `HudTypeSound`: generate 3 click clips + beep, pooled sources, pitch jitter, 30/s limit, volume and mute setting
- [x] 5.2 `TerminatorHud` calls it per newly revealed character (not on number refresh); beep when a table completes; test the rate limiter in edit mode
- [ ] 5.3 Have the wearer listen to the typing clicks and record whether they are audible and comfortable. No custom sample work unless needed after review.

## 6. Wrap-up

- [x] 6.1 Add components to `HyperDreamSceneBuilder`, rebuild the scene, run edit-mode tests
- [ ] 6.2 Compare the complete scan sequence in the shared cast against 3–8 s of the reference; record findings and update CHANGELOG.
