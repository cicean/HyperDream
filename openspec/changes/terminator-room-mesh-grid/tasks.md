## 1. MRUK Room Mesh & Anchor Grid Provider

- [x] 1.1 Create `TerminatorRoomGrid.cs` (and register/wire it under Terminator filter lifecycle in `FilterController.cs`) to query `MRUK.Instance` (`GetCurrentRoom()`, `GlobalMeshAnchor`, and `MRUKAnchor` planes/volumes) when Terminator is active, handling `LoadSceneFromDevice` / Space permission gracefully when no room scan exists
- [ ] 1.2 Build world-locked wireframe/grid geometry from `GlobalMeshAnchor` (barycentric triangle wireframe or world-space planar grid) and `MRUKAnchor` (`PlaneRect` / `VolumeBounds` oriented planar grids) with a `MeshCollider` / ray-plane target lookup for the center reticle

## 2. 3D Grid Shaders & Scan Sweep

- [ ] 2.1 Create `HyperDreamTerminatorRoomGrid.shader` rendering crisp anti-aliased world-locked cyan/white (`TerminatorHud.MeshColor` / `LineColor`) wireframe/grid lines with localized radial/sweep reveal around the active scan hit point
- [ ] 2.2 Create `EnvironmentDepth` fallback surface-fitted 3D grid pass (5-tap plane-fit + world-space grid `fwidth`) for unscanned rooms or dynamic objects not present in `MRUKRoom`

## 3. Terminator Scan Integration

- [ ] 3.1 Update `PersonDetector.cs` and `ObjectHighlight.cs` to suppress the 2D `ContourOutline` loop when a 3D MRUK grid or `EnvironmentDepth` surface grid is active, while keeping `SCAN LEVEL`, `VISUAL`, `ANALYSIS`, `ASSESS`, and corner-bracket fallback for living targets intact
- [ ] 3.2 Expose live tuning parameters (`gridSpacing`, `gridRevealRadius`, `gridAlpha`, `useRoomMesh`) via `LiveTuning` for rapid headset tuning

## 4. Device Verification

- [ ] 4.1 Build Android APK with 0 errors and verify in Quest 3 headset that scanned walls, tables, and furniture display world-locked 3D grids with zero stereo edge drift during head movement
- [ ] 4.2 Verify fallback behavior in an unscanned area or on moving/dynamic objects and confirm 72 Hz / acceptable frame rate in Terminator mode
