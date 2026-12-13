## Context

`ScanQueue` already selects one track and maintains a cooldown. `PersonDetector` refines a mask against left-camera brightness using `ContourTracer.Snap`; `ObjectHighlight` can replace that contour with brackets. Neither brackets nor a contour on a common fixed-distance plane demonstrates binocular fit. The archived Room trial found refrigerator rays often hit the wall, and the measured-plane mug trial improved one eye without fitting both.

## Goals / Non-Goals

Make attention advance between identifiable instances while a single clean silhouette follows the selected object in the headset. Do not infer the film's implementation from its visuals. A whole-room mesh, dense reconstruction, face analysis and redesign of unrelated filters are not goals.

## Decisions

1. Keep `ScanQueue` as the sole selector. Key the analysis panel, eye pair and reveal to its current track. Retain visited instance IDs during a pass rather than relying solely on expiring cooldowns; reset when the pass ends. Preserve existing priorities and lost-target handling.
2. Match the selected instance in synchronized camera frames using capture poses, calibrated correspondence constraints and agreement with the instance mask. Class alone is insufficient for neighboring boxes. Use reliable stereo correspondences as sparse 3D support for registration, not a single median distance for a near outline (see decision 8).
3. Use a mask per eye as the exterior prior; refine only near that boundary using consistent local color or luminance contrast. Reject interior seams, preserve corners and smooth across frames of the same track. Color inversion adds no boundary information. Start with a cropped second-eye pass on the selected object rather than doubling full-scene inference.
4. Project through the calibrated camera-to-display-eye transforms at presentation time. Camera pixels are not headset viewport pixels. Render the correct contour per XR eye and keep a consistent apparent stroke width. Gate both eyes together on stale or ambiguous input; a suppressed large outline is a missed scan, not a passing result.
5. Prioritize large objects by physical-size evidence where available (class and calibrated extent); do not demote a distant refrigerator solely for taking up few pixels. Use apparent resolution when judging whether a smaller contour is trustworthy.

6. Increase the instance mask resolution by exporting the segmentation model at 640 input (160 × 160 mask prototypes) instead of 416 (104 × 104). Use the class-agnostic FastSAM mask for a large selected object with no COCO class. Refresh it while that object is the scan target rather than only every few seconds.
7. Fit edges in a crop around the selected object, taken from the unfiltered full-resolution camera frame. Compute an RGB color-difference gradient and multiply it by a band that peaks at the mask boundary. Search a wider normal range than the current 5 model pixels, then enforce continuity along the loop so one strong interior seam or label cannot pull a segment inward. Where the combined evidence is weak, keep the mask boundary rather than snapping to noise.
8. Draw the fitted loop in each eye's own camera-image coordinates on that eye's feed quad. Each eye sees only its own camera image (the feed shader clips by `_Eye`), so a line drawn at the image position of the edge fits that eye's view at any depth. Obtain the right-eye loop by transferring the left loop with per-point stereo disparity (or from a right-image mask), interpolating disparity along the loop. Use depth only to reject mismatched points, not to place the line in the room. Trial result: room placement by per-point depth was accepted for 11 of 13 attempts, but the fixed-plane outline shown before acceptance and sparse matches on flat surfaces left many scans misfit.

## Risks / Trade-offs

- Weak boundaries and occlusion: constrain refinement by the selected mask, discard uncertain correspondences and do not invent hidden edges.
- Head motion and rendering latency: log capture/display timing and compare stationary and slow-pan errors. First prove camera-to-eye registration on both sides; do not tune line styling to hide a registration failure.
- Larger model input and the edge pass add GPU and CPU cost; the edge pass is limited to the target crop and runs only while a target is shown. Fall back to the 416 model if frame time regresses materially.
- Additional inference cost: reuse buffers and refresh only the active subject. Compare frame time and detection-to-reveal latency on device before retaining the path.

## Migration Plan

Trial behind a Terminator-only switch. Record both eye viewports of the accepted seam/crop build and candidate with the same objects, positions and reveal phase. Include wearer feedback; reinstall the accepted build if either eye fails. No Room rescan or new spatial permission is part of this proposal.

## Open Questions

Task 1.2 result: with one consensus depth from 32 contour samples, the wearer judged the refrigerator's left and lower edges fitted in both eyes at about 5 m. At about 2 m both the depth-placed loop and the existing outline missed the oven, and the 2D contour extended past the window frame. Open: does per-point depth with the combined edge fit meet the 2% tolerance near?
