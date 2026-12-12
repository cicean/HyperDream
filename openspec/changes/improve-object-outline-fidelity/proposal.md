## Why

The white scan line sometimes looks like an abstract shape laid over a household object rather than a pen following its visible edge. Edge fit is the first release gate: a smoother animation, denser face mesh or brighter HUD cannot repair the wrong silhouette.

## What Changes

- Compare the raw mask, traced line, edge-adjusted line and displayed line against the **same frozen frame**. Correct the first stage that measurably loses the edge.
- Preserve visible corners and concavities. Test a cabinet corner, a mug handle and a dark object beside a stronger background edge; do not reward an outline just for being smooth.
- Compare still and slow-pan results independently. Keep frame pacing, caption visibility, red-grade contrast and panel transitions as secondary checks.
- Use a controlled Quest 3 comparison of master and the rebased branch. The existing phone cast is evidence about the master APK, not a result for the tuning branch.

## Capabilities

### New Capabilities

- `object-outline-fidelity`: observable edge fit for decorative scans of inanimate objects, with timing and presentation acceptance checks.

### Modified Capabilities

None. This narrows the active `terminator-fidelity` plan into a verifiable object-outline deliverable; it does not replace that change.

## Impact

Primarily the object path in `PersonDetector`, `ObjectHighlight`, `ContourTracer`, and their EditMode tests. No new model, dependency, permission or camera-frame storage is proposed. Person tracking, face analysis and other filters are outside the change.
