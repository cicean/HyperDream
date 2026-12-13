# HyperDream test notes

## Object-outline baseline (2026-12-12)

The Quest 3 initially had package `com.chokedbroccoli.hyperdream`, version 1.0 / code 1, with headset camera permission granted. The backed-up installed APK has SHA-256 `34aa9b29f19abf102c93985a0411cdad150af201b0b34dc94b87c28ecde94e16`. Its Unity metadata matches the master build below but the APK and compiled binary hashes differ, so its exact source revision is not established.

On the same headset, development builds from master `d91c11f2da0c1efa6446f9f6df868815cc597331` and tuning `1a54456077b7015f4fc0c65966e6f748085095e1` were compared using the same cast and room. Both builds initially failed because OpenXR and OVR supplied duplicate native loaders. With approval, only their generated Gradle copies were adjusted to keep the OVR loader used in the original APK; the source snapshots were unchanged. Both APKs have the same loader hash as the original. The camera permission remained granted. Unity's readout targeted 72 Hz; the active display reported 72 Hz during the tuning trial.

The phone casts show misplaced or irregular scan lines on the refrigerator and other kitchen objects in both builds, with no clear visible improvement from tuning. One tuning recording included a person, so a second stationary, unobstructed clip was captured. These are qualitative cast observations, not matched-frame edge measurements, controlled performance trials, or proof of the first failing pipeline stage. Local recordings are session artifacts, not project files.

EditMode synthetic fixtures measure the drawn line and the annotated outer boundary in both directions. Before the object-path adjustment, the cabinet scored 100% in each direction and the mug 97.0% / 92.5%. On the competing-seam fixture, the trace scored 87.7% / 87.2%, falling to 61.4% / 61.4% after snapping; one corner was already outside tolerance before snapping. With less object-mask blur, tighter polygon fitting and multi-scale edge support, the cabinet scored 100% / 100%, the mug 97.8% / 93.4%, and the competing-seam fixture 100% / 100% with all marked corners inside tolerance. These synthetic results do not identify the cause of the device cast.

Crop refinement now requires the same class and an actual intersection-over-union above 0.3 for classified objects. Class-agnostic refinement still matches by overlap alone. A rejected crop is rate-limited without suppressing subsequent full-frame contour updates. A development candidate started on the Quest and logged both rejected crops and an accepted refrigerator crop with 0.96 overlap. This prevents specific incorrect associations but has not been shown to fix the refrigerator or the stereo offset.

On one frozen left-camera refrigerator capture with crop refinement enabled, the mask, trace and snap visually covered the complete refrigerator. The displayed outline captured at the same time was visibly wider and displaced. It came from an earlier detection, however, so this observation does not isolate a same-frame placement error. This one capture is not a quantitative fit measurement and does not establish right-eye alignment.

Two later left-eye captures, with and without crop refinement, likewise showed a complete refrigerator in the trace and snap. The captured displayed line after inference differed from the intermediate outline; other live HUD elements overlapped the diagnostic panel, so the images alone do not quantify that difference. Both snapshots were deleted after local inspection.

On the same stationary refrigerator, a temporary numeric probe compared box-relative contour points with their projection back into the left-camera viewport. With the old axis-aligned display rectangle, sampled mean errors were 0.0069-0.0080 of the viewport and maximum errors were 0.0176-0.0200. Mapping the four box corners onto the camera-frame plane reduced sampled mean errors to 0.0004-0.0010 and maxima to 0.0007-0.0015. These are projection-consistency measurements, not measurements against a hand-marked refrigerator boundary; the samples were not matched performance trials and do not verify the right eye or motion.

The user reported that the new candidate looked noticeably better in the headset. This qualitative observation does not replace the per-fixture still and slow-pan measurements.

After `c88f85d`, the same-input diagnostic build was exercised on Quest without saving screenshots. The refrigerator produced 96 displayed segments in a full-frame capture and 94 in a cropped capture. These counts confirm that each rendering path produced a display layer, not that it met the edge-fit threshold. The temporary tuning configuration was removed afterward.

The competing-seam regression now samples the same annotated synthetic scene at full size and through a centered 75% crop, using the corresponding trace and snap settings. In the legacy path, fitted corners exceeded the 1.04-pixel tolerance in both views (1.50 full-size, 1.12 cropped). Both views first fell below the perimeter threshold at snap: 87.7% / 87.2% to 61.4% / 61.4% full-size, and 97.4% / 97.0% to 71.9% / 71.9% cropped. With the corner-preserving trace already in `c88f85d`, the crop reached 100% / 100% at trace, then fell to 75.8% / 76.2% at snap. Strengthening the wider-edge check and rejecting candidate gradients that reverse on either side improved the cropped result to 84.1% / 84.4%, with a worst marked corner of 0.81 pixels. The full-size result remained 100% / 100%. This isolates a snap failure in the synthetic crop; it does not exercise production letterboxing, model inference, or headset display placement.

On Quest 3, the installed crop/seam candidate (`outline-seam-crop-candidate.apk`, SHA-256 `07c1e1a7e30f4cb078b2747b57cd9436b385a274b93be07c0655c3272f74d721`) replaced the same-input diagnostic candidate with diagnostics off. In the follow-up refrigerator check, the headset wearer reported less of the previously observed erroneous outlining and found the new build acceptable. This was a qualitative check without captures. It does not establish per-eye alignment, per-condition fit, or the crop-on/off diagnostic comparison.

The same candidate's stationary cup check captured one fully revealed `CUP` outline after triggering on the scan-start log. The line extended below the countertop in both compositor viewports. Approximate manual polylines in screenshot pixels put line fit / edge coverage near 4% / 4% in the first viewport and 3% / 3% in the second, using 2% of each annotated cup width. The handle extremity was about 10 px and 26 px from the drawn line, respectively (tolerances 3.5 px and 3.3 px). These are estimates from one distorted stereo image with partial HUD overlap, not calibrated per-eye measurements; the large miss is visible in both views. The screenshot does not isolate mask, trace, snap or projection. The slow-pan trial did not produce a matching cup scan within its capture window, cabinet frames did not contain a complete cabinet outline, and the competing-seam prop was not scored. No images were retained.

In a subsequent refrigerator check on the same APK, both headset viewports showed the stationary scan outline on the adjacent unit, not on the refrigerator. The HUD's `MODEL 419` corresponds to track 541 among the logged refrigerator tracks. The captured slow-pan scan was `MODEL 864` / track 533: its outline followed the refrigerator in the first viewport with some corner error, but was visibly left of the appliance in the second. These are different tracks, so the pair does not show that movement improved fit. Logs in the same session show the main refrigerator detection near viewport center at 0.87–0.91 confidence and a separate, off-center same-class detection at about 0.08; the latter score was not logged against track 541, so this is not yet a score-cutoff diagnosis.

Approximate fit in the distorted screenshots, with tolerance 2% of the annotated refrigerator width in each viewport: stationary 0% / 0% in each viewport (corner errors about 15–109% of width in the first and 27–118% in the second); slow pan about 74% / 70% in the first and 4% / 4% in the second (corner errors about 2–9% and 4–17%, respectively). The stationary sample is a wrong-target scan, not a measure of how well the centered refrigerator track renders while still. The slow-pan result does not isolate camera depth, capture timing, or per-eye projection. These were single samples with manual reference polylines, not calibrated acceptance results. Screenshots were deleted.

A temporary numerical stereo probe correctly encountered the same refrigerator track (73) in the stationary and slow-pan windows. Its runtime log reported both cameras playing and `hidden=True`: Terminator displays Quest system passthrough, not the app's two camera feed quads (`HUD.asset` sets `systemPassthroughOnly`). The probe mistakenly required visible feed quads, so it measured no usable frame offsets or depth. The staged probe now distinguishes streaming from feed visibility; that revision has not been run on Quest. The working candidate APK was restored and the temporary tuning file removed. No pixels were saved, and the probe did not change app permissions or normal rendering.

The corrected numerical probe (`outline-stereo-system-probe.apk`, SHA-256 `2c1cbdb6a8d41e0d7aeea3fb0f9711a7111aa24380b2443c895d32b39e8626c7`) measured a 0.063 m camera baseline and four camera pairs with 0.0 ms reported timestamp difference. Those pairs returned 0–4 accepted patch matches out of 35, below the depth-agreement gate, including two pairs with a textured reference against the refrigerator. One additional pair lagged by 16.7 ms and was rejected before matching. The logged head speed was 0.0 deg/s in the matched-timestamp attempts, so these results cannot exclude a motion-time contribution. They do not measure display/pose skew or establish the refrigerator depth. Restored the same working candidate and removed temporary tuning; no pixels were saved.

A local 20-second headset recording of a hard-sided box on the counter confirmed that the outline labeled `MICROWAVE` (HUD model 988) was on the box, while other scan cycles selected the background refrigerator and oven. For a completed box reveal, the outline in the first compositor viewport followed the box more closely; in the second, the left segment was visibly inside the box and the right segment outside it. This rightward mismatch is the opposite of the earlier second-viewport refrigerator mismatch, which is consistent with a distance-dependent projection error. Neither target distance was measured for this comparison, and the recording did not establish the reported triangular failure. The video and extracted previews were deleted.

After the box was moved farther away, the wearer reported a poor box fit and a half-height refrigerator outline. The depth A/B produced no evaluable samples: the distant box fell below the probe's sampling gate. Logs included a microwave detection as small as 0.09 x 0.08 of the viewport, one full refrigerator detection about 0.17 x 0.39 with crop IoU about 0.95, and a separate partial refrigerator track about 0.08 x 0.19 with crop IoU 0.36-0.37. Box sizes and IoU alone do not identify the first failing stage. Neither stereo depth nor the field of view was changed.

A synthetic stationary box exposed a separate contour deformation: if the same loop started one corner earlier or later, the old 8-point alignment window could blend unrelated edges and cut the corners (about 0.179 box units of error versus 0.016 allowed). The object filter now searches the remaining offsets when the local match is outside the dead zone; the living-subject path retains its existing alignment window. A separate crop regression covers a same-class upper or side half that previously passed the IoU check at 0.50. Crop refinement now requires overlap along at least 60% of each tracked box dimension, so those fragments cannot replace a full-frame contour. A larger crop can still match a coarse box. These cases isolate two correctable failures, not proof that the reported distant objects are resolved on Quest.

On the previously accepted seam/crop APK, a subsequent 22-second recording of both headset viewports and the phone cast captured a revealed `CUP` outline (HUD model 125) on the same textured mug. The first headset viewport and the phone cast showed the line near the mug and handle; in the second headset viewport the left segment crossed the body and the right segment extended outside the handle by roughly a third of the annotated cup width. Other moments in the recording scanned nearby objects or showed only the analysis panel after the outline faded. This separates scan selection and timing from the visible stereo displacement on this particular scan. The cast and headset frames were matched by HUD model and reveal phase, not by exact capture time. This is not a calibrated fit score or a measured depth. The viewing position changed after the capture, so no matched candidate comparison was made. The accepted APK remained installed and the recordings were deleted after inspection.

With one-time consent for the existing Quest spatial-data permission, a temporary development build compared fixed 1 m placement with measured placement for the stationary refrigerator (track 1, HUD model 798). The same main detection stayed about 0.15 x 0.37 of the view; all nine sampled interior rays agreed near 4.78 m for the first measured reveal. A separate edge-of-view detection measured about 1.66 m and was not used for comparison. The first matched reveals in the two headset recordings show the right-view outline move from well inside the right edge to near that edge. The first viewport and phone cast remained near the outer contour but still showed local corner/edge misses. At the measured depth, the line was much thinner and visibly broken in both headset viewports and the cast. Unlike the depth-adjusted outline, the HUD stayed at its usual distance. The mesh still uses a fixed physical line width, so the distance change itself reduces its angular width. This trial did not verify both edge-fit thresholds, cup alignment, sustained line legibility, or scan latency. The trial was not retained: the previous APK was restored, the temporary permission grant was revoked, and tuning and recordings were removed. No environment-depth imagery was saved.

A temporary OpenXR metrics probe returned unavailable for app CPU time, app GPU time and compositor dropped frames. Unity's frame timing returned CPU samples but GPU time remained zero even with frame timing statistics enabled in the temporary project. The installed Quest performance tool did report sampled GPU time, but the short snapshot provided roughly one sample per second and no per-frame p95. No matched p95 CPU/GPU comparison can be claimed from these readings; the temporary probe was removed and the normal candidate restored.

A second Quest trial paired dual-view headset recordings with the phone cast for the same stationary textured mug (`CUP`, track 1, HUD model 798). The same development APK compared its fixed 1 m placement with a measured 0.26 m plane and distance-scaled stroke width. In the fixed-plane recording the right-view stroke crossed the cup and extended about a third of its width beyond the handle, even though the cast looked close. At the measured plane, the full stroke stayed legible and the right-view handle was much closer in two reveals, but the left-view stroke cut inside the rim and the right view still missed parts of the rim and handle. The cast also showed the new rim miss. These are visual comparisons of comparable reveal phases, not full fit or coverage scores. The result rejects using one measured interior depth for the entire outline as a binocular fix. Each eye must follow its own visible boundary of the same physical object; matching left and right screen coordinates is not the goal. The refrigerator and slow pan were not retested in this trial. The trial code was withdrawn, the previous APK and permission state were restored, and the tuning file and recordings were removed.

Per-eye baseline (2026-12-12, `per-eye-edge-outline` task 1.1): the accepted APK (SHA-256 `07c1e1a7…d721`) was reinstalled with spatial-data permission off, and two 20-second dual-view recordings were made. The kitchen pass covered the refrigerator, island and laptop. The second pass covered the oven, an iHerb box on the counter and a mug; the box was labeled `MICROWAVE` and the mug `CUP`. Both views showed the same scan instance and reveal phase. The fixed-plane error was visible: the grid and outline fragments landed in different places relative to the object in each eye. Visible failures:
- The refrigerator scan showed its readout but no complete silhouette.
- Oven and dishwasher scans drew broken, dashed fragments or an open `UNID` stroke below the oven, not on an edge.
- A stray outline appeared over empty background.
- The `CUP` outline appeared for about 0.5 s and then disappeared while its readout remained.

The box silhouette was closest: near the box in the left view and shifted in the right. Reveal latency, by 0.5 s left-view sampling, was about 0.5 s from `SEARCH MODE` to the box outline. A scan step was about 2.4 s, the ScanQueue constant. VrApi reported 55–68 of 72 FPS over both passes. These are visual observations, not fit scores. Recordings and contact sheets are kept only in the local session artifacts.

Registration trial (task 1.2, development switch `outlineStereoCorners`, `stereo-corners.apk`): for the revealed scan target, the left-camera contour corners are matched in the synchronized right camera (0.0 ms skew, 0.063 m baseline) and a world-space cross is drawn at each triangulated corner, so each display eye renders it from its own pose. Usually 1–5 of 5–8 corners matched; the rest were flat, ambiguous or weak.
- Near, oven at about 1.1–1.7 m: crosses sat close to the oven window edges in both views, while the existing outline in the same frames was wavy and off the frame.
- Far, refrigerator: accepted corners were 4.87–5.60 m, but one sample also accepted a 0.50 m outlier. Visible crosses were on the refrigerator but not clearly on its silhouette corners.
- Box (`MICROWAVE`/`TOASTER`): corner depths ranged 0.88–1.30 m across samples.

Not scored numerically, so the 2%-width tolerance is not proven; the outlier and depth spread mean sparse corners without a consensus check would not meet it for the far and box cases. The crosses also inherit any 2D error in the left contour corner they are placed on.

Dense follow-up (`stereo-contour.apk`): 32 points spaced evenly along the displayed contour are matched the same way. The median depth is accepted only when at least 6 matches fall within 8% of it and they are at least half of all matches. The whole contour is then drawn as a world-space loop at that depth.
- In one 20 s pass, 2 of 9 samples were accepted: refrigerator 4.87 m (9 inliers, 0% spread) and oven 2.12 m (7 inliers, 6% spread).
- The refrigerator 0.49 m outlier was rejected.
- On the refrigerator, the loop's left and lower edges sat on the refrigerator in both views. Its upper right was cut diagonally, which is a 2D contour shape error rather than registration.
- Most points were still flat, weak or ambiguous, and the floor-mat UNID target was rejected. Updates are sparse (about one accepted sample every 10 s). VrApi reported 55–66/72 FPS.
- The wearer confirmed that the refrigerator loop's left and lower edges fit in the combined binocular view. The far case passes by wearer judgment. The near case is not yet confirmed, and nothing was scored numerically.
- Near retry (20 s at the island): no near target was accepted. The box was not detected; the island oven at 2.2–2.7 m was rejected four times with 3–8 inliers short of the half-of-matches rule; one chair sample at 3.2 m was accepted. Near registration remains unproven.
- After that recording, the island oven was accepted three times at a median of 1.52–1.58 m with 10–11 inliers. These loops were not recorded or seen by the wearer. No cup sample reached the probe and the iHerb box was not detected. The wearer judged the close cup acceptable; that was the existing fixed-plane outline, not the probe loop.
- Oven retry: the oven was accepted once at 2.12 m (11 inliers). The recording showed the probe loop and the existing ticked outline about 20 px apart, and the right-view outline extended past the oven window frame. The wearer judged both outlines off in the combined binocular view. Near registration fails the 2% gate as judged by the wearer; task 1.2 stops for design review.

### Development-only outline diagnostic

With an object actively being scanned, press left-controller Y to capture the next left-eye frame and cycle through mask boundary, trace, snap and the displayed line after inference; the next press closes the view. The diagnostic waits for the full outline reveal, pausing new inference runs during that target's reveal and holding scan progress during capture. It captures the rendered segments and labels an empty display layer explicitly. The display comparison uses the snapped shape from the frozen input, not a cached refinement or a blend of earlier shapes, while retaining normal box smoothing and projection. For a full-frame capture, this comparison does not replace the tracked contour. Live object and living outlines are hidden while the frozen panel is shown. The mask layer shows the entire thresholded boundary, including disconnected pieces and holes; its texel-width line is for diagnosis, not precision scoring. The camera timestamp and inference crop are shown. For a cropped capture, set `outlineDiagCrop` to `1` in the existing development tuning file before capturing; set `outlineDiagClass` to a COCO class id to wait for that class. Alternatively set `outlineDiag` to 1 through 4 to select a layer or 0 to release it; reset to 0 before capturing again. Set `outlineQuadProjection` to `0` to compare the previous object projection, or `1` for the camera-plane projection. The diagnostic uses an asynchronous readback because the camera SDK warns that a synchronous blit can read the previous frame. Its transient in-memory image is used for inference, not saved or sent. Device validation is still required.

Device: Meta Quest 3 (Horizon OS 209), Unity 6000.0.85f2, development build, package `com.chokedbroccoli.hyperdream`.
Measurements come from the app's own log line `[HyperDream] perf: ...` (every 4 s) and `[HyperDream] detect: ...`,
read over `adb logcat`. The on-screen readout (left controller X) shows the same numbers.

## 5.1 Measurements

### Indoor room (done 2026-11-15)

Filter: HUD (grayscale + red HUD + person detection on). 17 samples over about 70 s, a person walking in and out of view.

| Measure | Result |
| --- | --- |
| Frame rate | 68-72 fps against a 72 fps target (average about 70) |
| Camera frame age (latency) | 24-54 ms (average about 33 ms) |
| Person detection, one run | 150 ms with nobody in view, 220-256 ms with people in view |
| Frame rate while detection runs | 65-72 fps |

One sample of 0 fps with a 34 s detection run was the app paused while the headset was idle; it is excluded.

### Street scene

Not measured yet. Needs someone to wear the headset outdoors with the log running
(`adb logcat -v time Unity:I '*:S' > street.log`, or read the on-screen readout).

## What changed because of measurement

- First detection build ran the model in one go at 640x640: the frame rate fell to 43-45 fps and each run took 240-290 ms.
  Fix 1: run the model a few layers per frame (`ScheduleIterable`). Fix 2: re-cut the model to a 320x320 input.
  Result: back to 68-72 fps.
- The camera image is about 25-50 ms old when it arrives, and was drawn glued to the head, so it swam when turning.
  The picture is now fixed in the room at the head pose of its frame, and detection boxes are room-anchored and smoothed.
- The first detection run after launch takes several seconds on a cold start (shader and pipeline set-up); later runs do not.

## Checks against the spec

| Check | Result |
| --- | --- |
| Whole view filtered (centre camera feed + periphery system passthrough with the same grayscale look) | Seen on device, both normal and fallback mode |
| Permission denied: red notice, system passthrough kept, whole view still grayscale, no crash | Passed (permission revoked and locked with adb) |
| Permission granted again afterwards | Passed |
| Person box appears on a real person | Passed: `TARGET 001 / PERSON 89%`, box on the person |
| No frame stored or sent | Passed, see below |

### No frame stored or sent

- At the time of this earlier check, a code search over `Assets/Scripts` for file, directory, network, texture-encode and screen-capture calls
  (`System.IO`, `File.`, `Directory.`, `UnityWebRequest`, `HttpClient`, `WebClient`, `Socket`, `EncodeTo`, `ReadPixels`,
  `ScreenCapture`, `persistentDataPath`, `GetPixels`, `GetRawTextureData`, `AsyncGPUReadback`): no matches.
- The normal camera image path goes through the GPU texture and letterbox blit to the model. The later development-only outline diagnostic described above uses a transient image readback.
- The built APK has no `android.permission.INTERNET` (the build removes Unity's default one; checked with `aapt2 dump permissions`).
  The app therefore cannot send anything over the network.

## Licence note (before any release)

The person model is Ultralytics YOLO11n (from the Unity `inference-engine-yolo` repository), licence GPL-3.0 / AGPL-3.0.
That is fine for development on our own headset. For a store release we need a model with a licence that allows it, or a commercial licence.
The 320x320 file in `Assets/Models/yolo11n-320.onnx` is the original 640 model with its fixed sizes changed
(attention reshape, anchor grid, output length); it was checked on device by detecting real people.

## Open items

- 5.1: street measurements.
- 5.2: on-device session with the second headset owner (not run yet).
- 6.1: the Minecraft filter (replaced pixel art) is built; needs a look on device (press A on the right controller).

## Findings and next steps (to be completed after the second-headset session)

Findings so far:
1. Whole-view filtering works: centre from camera frames, edges from the system passthrough layer with matching look.
   A faint square edge between the two remains where the camera feed meets the periphery (the feed sits at a fixed 1 m).
2. Person detection runs on the headset at about 4-6 runs per second without hurting frame rate.
3. Boxes lag a person who moves quickly (detection takes 150-250 ms); they are smoothed and room-anchored to look steady.
4. The "permission denied" notice text is large; it should be smaller.

Next steps:
1. Run the street measurement and the second-headset session, then fill this section.
2. Decide the model / licence route for release.
3. Optional: target data lines (distance, speed) from box changes; sharper box labels.
4. Optional: depth-correct box placement (needs the depth API) to remove the small parallax at the screen edge.

### Colour-edge snap trial (task 3.4, `color-edge.apk`)

- Snap now uses the R, G, B planes of the unfiltered model input (colour difference, luminance sign) and a wider search (9 px traced, 8 px refined). EditMode 148/148 pass, including an equal-brightness red/green edge.
- Headset (`/tmp/ce.mp4`, 57–68/72 FPS): **no visible improvement**. Oven outline is a smooth blob ~1 door-width to the right of the door in the left eye and around it in the right eye; the rug outline is wavy and shifted between eyes. The error is dominated by placement (fixed-plane depth, per-eye shift) and the coarse 104 px mask shape, not by the final few pixels of snapping. Not accepted; 3.4 stays open.

### Per-point stereo depth trial (task 3.5, `stereo-depth.apk`, `outlineStereoCorners=1`)

- Each matched contour sample keeps its own depth if it agrees within 12% with its loop neighbours and 40% with the object median; depth is interpolated along the loop. When a loop is placed, the fixed-plane outline is hidden.
- Logs (`/tmp/sd.mp4`): 11/13 attempts accepted (previously about one accepted every 10 s). Oven 2.0–3.2 m with spread 6–35%; refrigerator 4.87 m; unnamed object 3.0–3.5 m.
- Recording: in the range-top frame (t≈21 s), both eyes put the line on roughly the same physical edge. In the near-oven frame (t≈9 s), the left-eye line still runs inside the door. The line is curved where the object is straight, because the shape still comes from the coarse mask. Placement is better; shape is not.

## Per-eye image-space outline trial (eye-space.apk, outlineStereoCorners=1)

- The first run was invalid: the headset switched to user 10, the app did not read tune.json and showed the old fixed-plane outline.
- Rerun under user 0, 30 s in the kitchen: oven 15/26 samples accepted, refrigerator 4/13 (median 4.87 m), sink 2/6, bowl 4/5.
- Near oven door: right-eye loop sat on the door frame. Far oven: both eyes put the loop in the same place, but the shape is the soft model mask (oven plus counter corner as one blob).
- Failures: some loops landed on the floor or cabinet side (wrong depth matches); many frames had no loop until a sample was accepted; no visible refrigerator loop; the box was not checked.
- Wearer verdict: better than before (the eyes agree more). Kept. Task 3.5 is not complete; next is 3.3 for shape.
