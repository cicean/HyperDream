## Why

The object outline is a 2D contour laid on a fixed-distance plane, but Quest passthrough is stereo. A wrong distance makes the line sit on the edge in one eye and off it in the other. A single measured depth for a mug improved one eye only, so depth must come from somewhere more reliable. The user already has a Room (Scene) scan, which gives stable geometry for large furniture and boxes.

## What Changes

- Read the existing Room scan (read-only) and use it to place outlines of **large objects** (refrigerator, cabinet, large box, table) at their real distance, so each eye's edge fit is consistent.
- Add a size tier: **large** objects must be stable; **medium/small** objects are fitted on a best-effort basis and hidden when fit is not trustworthy; **tiny** objects are ignored.
- Draw one merged outer contour per object. Do not split into fine segments or outline internal details; drop contours below a size threshold.
- Keep the existing contour/crop edge-fitting work.
- The spatial-data permission is enabled only for the trial and revoked afterwards. If the Room scan is outdated, ask the user to update it rather than rescanning silently.
- Acceptance is judged per eye in the headset; phone cast is auxiliary only. A trial that does not improve both eyes is rolled back.

## Capabilities

### New Capabilities

- `room-anchored-outline`: size-tiered outlines whose distance comes from the Room scan, with simple merged contours and per-eye edge-fit acceptance.

### Modified Capabilities

None.

## Impact

Object path in `PersonDetector`, `ObjectHighlight`, `ContourTracer`, and their EditMode tests; possibly a new Scene-reading component and a Quest permission entry in the manifest. Person, face and other filters are out of scope. Depends on the user's existing Room scan being present and recent.
