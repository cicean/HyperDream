## Why

In the Terminator filter, object scanning currently traces a 2D silhouette from the monocular passthrough camera segmentation mask (`PersonDetector` + `ContourTracer`) and projects it onto a fixed-plane quad (`OutlineQuad` / `ContourOutline`). Because the camera stream has monocular parallax, latency relative to system passthrough, and no surface depth variation, the white outline visibly drifts off object edges and looks jagged in stereo. Meanwhile, Quest 3 already provides world-locked 3D room scan geometry (`MRUK` `GlobalMeshAnchor` and semantic `MRUKAnchor` planes/volumes) as well as real-time `EnvironmentDepth`, which can render surface-conformal wireframe grids with zero stereo drift.

## What Changes

- Replace the 2D monocular contour outline (`ContourOutline` / `OutlineQuad`) during static room and furniture scanning in Terminator with a world-locked 3D wireframe / plane-grid overlay driven by Quest 3 Room Scan (`MRUK` `GlobalMeshAnchor` and `MRUKAnchor` semantic planes/bounds).
- When the Terminator scan reticle targets a scanned room surface or furniture anchor, highlight and sweep a clean 3D line grid across that surface/anchor (using `TerminatorHud.MeshColor` / `LineColor` aesthetics) instead of drawing a flat 2D outline loop.
- Add an `EnvironmentDepth`-based real-time surface-fitted 3D grid fallback (with optional corner-bracket lock for moving targets) when the reticle targets dynamic objects, people, or surfaces not covered by the static room scan.
- Keep existing Terminator HUD elements (`SCAN LEVEL`, `VISUAL`, `ANALYSIS`, `ASSESS`) and target tracking/audio intact, decoupling their layout from `ContourOutline` where needed.

## Capabilities

### New Capabilities
- `terminator-room-mesh-scan`: World-locked 3D wireframe and planar grid rendering for Terminator object/surface scanning using Quest 3 MRUK Room Scan meshes and semantic anchors, with real-time `EnvironmentDepth` surface-grid fallback for unscanned or moving targets.

### Modified Capabilities
<!-- No existing specs in openspec/specs/ are modified. -->

## Impact

- **Scripts**: `Assets/Scripts/PersonDetector.cs`, `Assets/Scripts/ObjectHighlight.cs`, `Assets/Scripts/FilterController.cs`, plus a new MRUK room-mesh / depth-grid overlay controller for Terminator.
- **Shaders/Materials**: New or extended Terminator wireframe/grid shader(s) supporting `GlobalMeshAnchor` barycentric wireframe and `EnvironmentDepth` world-locked surface grid.
- **SDK / Scene**: Uses already-present `Meta.XR.MRUtilityKit` (`MRUK`) and `Meta.XR.EnvironmentDepth` (`EnvironmentDepthManager`) on Quest 3; requires Scene/Space Setup permission handling where MRUK room data is queried.
