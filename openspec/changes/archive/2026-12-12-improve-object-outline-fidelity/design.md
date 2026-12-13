## Context

The reference car shot reads as a line following a roof, not a wireframe shell. The cabinet cast on the installed master APK shows the reported mismatch, but one frame cannot distinguish shape error from overlay displacement. The tuning commit changes face-mesh detail, not the object outline. Six recent master samples ranged from 46 to 68 fps at a 72 Hz target, with frame age from 23 to 104 ms. These are spot readings, not controlled benchmarks.

`ObjectHighlight.Set` draws `outline.Shown`; the facet and cuboid helpers are not the active path. `ContourTracer.Trace` operates on a 104-square mask, chooses one loop, and fits a polygon or smooths it before resampling. `Snap` seeks luminance edges. `RefineObject` can replace the outline using a cropped input. The displayed outline is finally positioned using a smoothed box. Existing tests cover discs, corners, noisy masks, letterboxing and a simple snap; passing them does not establish accuracy on cluttered fixtures.

## Goals / Non-Goals

**Goals:** Identify the first stage that loses the boundary of a household prop, fix that stage, and demonstrate a visibly better fit on-device without a frame-time regression. Preserve the existing clockwise reveal.

**Non-goals:** A mesh for every surface, outlining internal holes, a heavier detector, changes to living-subject behavior, rebuilding every scene in the MP4, or permanently recording camera frames.

## Decisions

1. **Compare like with like.** Use synthetic fixtures with known outlines in EditMode. On Quest, provide a development-only, in-memory freeze of a household prop with four selectable overlays: mask boundary, trace, snap and final displayed line. Label the capture time, crop and eye. Compare in the same viewport before evaluating the external cast; never mix a stale mask and a newer camera image to score geometry.
2. **Choose the correction from evidence.** If the raw mask loses a corner, compare the existing cropped refinement against the full-frame mask. If the trace cuts across an otherwise correct corner, compare with polygon fitting disabled. If a valid trace jumps to a drawer seam, compare before and after snap and reject the unsupported displacement. If all intermediate shapes agree but the displayed line shifts, check crop/letterbox conversion, camera pose and displayed-box placement before changing the tracer. More vertices alone cannot restore a missing edge.
3. **Score both fit and coverage.** On the fully revealed line, sample equal distances along the drawn line and the hand-marked visible *outer* boundary. Score both directions so a tiny accurate fragment cannot pass. Exclude only pre-marked occlusions, not hard corners. Report each fixture and motion condition separately.
4. **Keep the rendering budget visible.** Compare identical build type, headset refresh, lighting, camera permissions and casting state. Warm each build; run three 30-second trials per condition. Record p95 CPU/GPU frame time, missed frames and camera-frame age separately. Profile HUD string formatting, diagnostic logs and mesh uploads only if the timing trace implicates them. Treat 13.9 ms as the 72 Hz budget, not the cast video's frame interval.
5. **Review composition after edge fit.** Compare a cast with phone controls hidden against the headset view before moving captions. Check red midtones, white text contrast, and a single foreground panel during transitions. Review the denser mesh separately on a frozen presentation panel; do not credit it as an object-outline improvement.

## Risks / Trade-offs

- **A high-contrast seam can look more convincing than the real edge.** Include a competing seam in the fixture, and score against the annotated boundary, not the strongest gradient.
- **Still frames conceal motion lag; casts introduce cropping and delay.** Repeat the same slow pan per build and keep headset timing separate from phone timing.
- **Diagnostics can alter performance or expose imagery.** Keep freezes opt-in, local and transient; measure normal-mode performance with diagnostics off. Use synthetic props for shareable evidence.

## Migration Plan

No persisted data or permission changes. Compare against both master and the unmodified tuning APK. Keep the existing object rendering path available for A/B evaluation until the criteria pass; revert only the object-path adjustment if it regresses.

## Open Questions

Which stage first loses the cabinet corner on the rebased APK? Does the lower caption clip inside the headset or only on the phone? The matched-frame and uncropped-view checks must answer these before selecting fixes.
