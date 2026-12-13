# Tasks

These are transferred, unverified follow-ups. A checked box in a historical change is not new device evidence. The source identifiers below refer to `tasks.md` in:

- **F**: `../archive/2026-12-12-terminator-fidelity/`
- **H**: `../archive/2026-12-12-terminator-hud-vision/`
- **O**: `../archive/2026-12-12-terminator-object-highlight/`
- **S**: `../archive/2026-12-12-terminator-scan-parity/`

Keep the original specifications and supporting analyses at those paths for full acceptance detail; later reviewed dispositions supersede older box/zoom and shader-replacement tasks. No unchecked historical task is claimed complete by this transfer.

## 1. Household-object edges: highest priority

- [ ] 1.1 Complete `../improve-object-outline-fidelity/tasks.md` for matched-frame diagnosis, synthetic fixtures, measured two-way fit, corners and on-device still/slow-pan trials; reference its results here. Preserve the old smooth closed line, clockwise pen and 80% within 2% criteria. (F 1.1, 1.3, 1.5, 1.6)
- [ ] 1.2 Verify contour blending, dead zone and stability, including a still target over five seconds and synthetic noisy masks: no point moves more than 0.3% of box size per consecutive frame; confirm motion follows the object without unacceptable lag. Investigate the existing filter rather than assuming a specific spring is needed. (F 1.2, 7.2)
- [ ] 1.3 Test two overlapping props and overlapping boxes without silhouette overlap: visible edges solid, only truly hidden edges dashed. Test the per-point silhouette logic; consider environment depth only if the existing presentation fails. (F 1.4; O 3.4)

## 2. Scan order and presentation

- [ ] 2.1 Use the shared device cast to check a row of objects scans one at a time from the current view centre outward, with progressive pen reveal, hold and fade; record frame rate and compare the complete sequence with film seconds 3–8. (O 3.5, 6.2)
- [ ] 2.2 Verify active captions remain in the headset viewport, standing pages fade during object, body and head scans within 0.3 seconds and do not obscure the scan tables; distinguish phone-only clipping. Correct confirmed failures. (F 5.1)

## 3. HUD, colour, search and sound

- [ ] 3.1 On the headset turn the head in bright and dim scenes: confirm full-field red, no feed-edge colour step or dark rectangle, and usable exposure after lights change; correct only a confirmed failure. (H 1.3, 3b.4)
- [ ] 3.2 Review the red look, lack of border, data blocks, compass and grid against the reference in a moving cast; separately measure the feed, text, outline and mesh colours against F design decision 7 and its spec. (H 4.2; F 7.1)
- [ ] 3.3 Review and test `SearchMode` timing: one-second idle, grid growth, moving lines and hopping reticle, captions, blinking square and acquisition hand-over; verify unknown-object scenes. Resolve the outstanding idle-versus-detected trigger choice. (F 4.1–4.3; F 0.1 question 3)
- [ ] 3.4 Compare search presentation with film seconds 59.4–60.2 on device and record differences. (F 4.4)
- [ ] 3.5 Have the wearer check typing clicks and completion beep are audible and comfortable, including mute; consider an optional sample override only if feedback warrants it. (O 5.3)

## 4. Performance and latency

- [ ] 4.1 Run the matched object-edge trials with diagnostics off as specified in `improve-object-outline-fidelity`; report p95 CPU/GPU frame time, missed frames and camera-frame age. The median trial p95 for each CPU and GPU must be no more than 5% worse than baseline. (F 2.1; O 3.5)
- [ ] 4.2 Check the historical separate device gate of at least 66 fps for 30 seconds with a person in view. (H 4.3)
- [ ] 4.3 Later, benchmark person detection and per-stage GPU/frame time across `detectLayers` under controlled conditions; record a results table, compare the approximately 250 ms target and the 300 ms/66 fps acceptance. (F 2.1)
- [ ] 4.4 Later, evaluate pose on a person crop at scan start and no more often than every 1.5 seconds, objects every third detection cycle versus people every cycle, and layer budget/prediction lead. Check pose adds at most 80 ms and resolve whether reduced update rate is acceptable for fast arms. (F 2.2–2.4; F 0.1 question 4)
- [ ] 4.5 Later, record a walking person at 1 m/s and verify outline lag is less than half their width. (F 2.5)

## 5. Living subjects and face: deferred

- [ ] 5.1 Review the remaining F gap analysis, design and proposal questions; record decisions without retrospectively claiming approval. Defer the face-model choice; any MediaPipe download or `tf2onnx` installation requires explicit separate approval. (F 0.1–0.2)
- [ ] 5.2 Check the near-body scan against film seconds 16.4–24, including silhouette, top-to-bottom band, body grids and text. Correct real-arm grid placement and wrapping if the device check shows offset. (S 3.5, 7.4)
- [ ] 5.3 Check the far-head analysis on a moving person against film seconds 40–46, including the fixed captured image, timeline, no interruptions and return to the view. (S 4.4, 7.3)
- [ ] 5.4 Decide the deferred face-landmark model versus a fitted template; if approved, export/import the model, fit a lower-face triangulation on the frozen capture, draw from the chin, and test the pose-keypoint fallback fit. Compare against film seconds 40–47. (F 3.1–3.4)
- [ ] 5.5 Add and test the image-enhancement stage and its `HUE1` through `BLUR` readings if not already present. (F 7.3)
- [ ] 5.6 Add and test speech, expression, gaze and motion readouts, including the mouth-open rule and seeded fallback. (F 7.4)
- [ ] 5.7 Add and test the fictional database sequence: 12 profiles, stable selection by track id, querying dots, typed match criteria, match/identification and target-acquired stages; resolve the profile-selection decision first. (F 7.5; F 0.1 question 6)
- [ ] 5.8 Compare the face/readout and database presentation against film seconds 24.9–27.5 and 40–47.3 on a device cast. (F 7.6)

## 6. Overall acceptance and handoff

- [ ] 6.1 Re-score the F gap table using a new 60-second phone cast; share footage when appropriate but capture missing scenes separately. (F 6.1)
- [ ] 6.2 Score the original S film rubric on device, aiming for at least 70/100, and record the score and evidence. (S 6.3)
- [ ] 6.3 Cross-check the archived O 3.3–3.6 dispositions against device results without reviving the superseded shader replacement; run EditMode tests, build and install, and update the changelog with findings. (S 6.4; F 6.2; O 6.2)
