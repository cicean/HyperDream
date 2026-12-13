## 1. Establish the baseline and prove registration

- [x] 1.1 Record the accepted build's stationary and slow-pan scans of a refrigerator, adjacent boxes and a mug on Quest 3. Identify the selected instance and reveal phase in both eye views; record frame time and reveal latency.
- [x] 1.2 Behind a Terminator-only trial switch, pair capture timestamps and poses, register sparse box corners to each display eye and measure near/far errors. Stop for design review if registration alone exceeds the 2%-width tolerance. Result: far consensus depth passed by wearer judgment; near failed and is carried into 3.3–3.5.

## 2. Keep the scan on one instance

- [ ] 2.1 Update scan-pass memory and size eligibility. Test three same-class objects, a small head turn, track loss, a distant large object and a tiny excluded object.
- [ ] 2.2 Bind the active instance, paired image regions, reveal and readout to one track and capture pair. Test rejection of neighboring, stale and mismatched observations.

## 3. Fit and display the silhouette

- [ ] 3.1 Refine the exterior mask in each eye using local contrast and temporal continuity. Test low contrast, a competing seam, partial occlusion and a cropped neighbor without inventing internal contours.
- [ ] 3.2 Render a thin white silhouette only to its corresponding eye. Verify binocular suppression and recovery after missing evidence, small-object fallback, and unchanged behavior outside Terminator.

- [ ] 3.3 Export the segmentation model at 640 input and use class-agnostic FastSAM masks for large unnamed targets, refreshing while targeted. Verify the iHerb box is inspected and record frame time against the 416 build.
- [ ] 3.4 Fit the outline to the mask boundary weighted by RGB color difference in the unfiltered full-resolution camera crop, with a wider search and loop continuity. Add EditMode tests for an interior frame, a weak edge and a label.
- [ ] 3.5 Draw the fitted loop in each eye's camera-image coordinates on that eye's feed quad: the left loop from the left image, the right loop transferred by per-point stereo disparity, with depth used only to reject mismatches. Verify the near oven and box and the far refrigerator in both eyes with the wearer.

## 4. Accept or roll back on device

- [ ] 4.1 Repeat baseline scenes on the candidate. Score both directions of fit separately in each eye; count missed large-object scans, verify scan order and HUD identity, and compare frame time and reveal latency.
- [ ] 4.2 Record the wearer's binocular result and retain only if both eyes pass and improve. Otherwise restore and verify the accepted APK. Remove trial settings and document the outcome without marking failed acceptance as passed.
