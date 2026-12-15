## Context

HyperDream's Terminator filter (`FilterController` + `PersonDetector` + `ObjectHighlight` + `TerminatorHud`) currently renders object scan outlines using a 2D monocular segmentation mask (`ContourTracer`) projected onto a head-relative quad (`OutlineQuad` / `ContourOutline`). Because the Quest 3 passthrough camera API provides a monocular, delayed RGB stream, the projected 2D silhouette suffers from stereo parallax mismatch and edge drift against the real passthrough view.

The project already includes `Meta.XR.MRUtilityKit` (`com.meta.xr.mrutilitykit` 209.0.0) with an `MRUK` GameObject in `Main.unity` (`DataSource = Device`, `LoadSceneOnStartup = false`) and `EnvironmentDepthManager` (used by `MatrixRain` and `MinecraftWorld`).

## Goals / Non-Goals

**Goals:**
- Render world-locked, stereo-accurate 3D wireframe/grid overlays for scanned room surfaces and furniture using Quest 3 Room Scan (`MRUK` `GlobalMeshAnchor` and `MRUKAnchor` planes/volumes).
- Replace the drifting 2D `ContourOutline` loop for static objects/surfaces with a surface-conformal line grid that matches the scanned surface's orientation and boundary.
- Provide an `EnvironmentDepth`-based world-locked 3D surface grid fallback (plus optional corner brackets for moving targets) when no MRUK room scan covers the targeted object.
- Preserve Terminator's scan pacing, `SCAN LEVEL` / `VISUAL` / `ANALYSIS` / `ASSESS` HUD text, and sound cues.

**Non-Goals:**
- Changing the Terminator red monochrome feed (`HyperDreamFilterTerminator.shader`) or `RedRamp` passthrough LUT.
- Training or replacing the YOLO model (`PersonDetector`) for class recognition.
- Full-room continuous occlusion/physics collision beyond what is needed for the scan grid overlay.

## Decisions

1. **Two-tier 3D grid source: MRUK Room Mesh/Anchors primary, `EnvironmentDepth` surface-fitted grid fallback**
   - *Rationale*: MRUK `GlobalMeshAnchor` and `MRUKAnchor` (`PlaneRect` / `VolumeBounds`) are world-locked 3D geometry built from Quest 3 Room Scan, giving crisp, zero-drift stereo alignment on walls, floors, tables, couches, and screens. However, MRUK does not contain moving objects (people, pets) or unscanned rooms. Falling back to a world-locked `EnvironmentDepth` plane-fitted grid (using the same depth reprojection + 5-tap plane-fit technique proven in `HyperDreamMatrixRain.shader`) ensures the filter still works in unscanned rooms or on newly placed/moving objects.
   - *Alternative considered*: Pure MRUK-only (would leave unscanned rooms and dynamic targets with no grid) or pure `EnvironmentDepth` (still has ~50–80 ms depth latency and coarser edges compared to MRUK's static mesh).

2. **Barycentric / planar wireframe shader for MRUK meshes rather than `GL.Lines` or `LineRenderer`**
   - *Rationale*: `GlobalMeshAnchor` can contain thousands of triangles. Splitting/indexing triangle vertices with barycentric coordinates `(1,0,0), (0,1,0), (0,0,1)` (or using `fwidth` / geometric UV grid on `MRUKAnchor` planes) lets a single draw call render crisp anti-aliased grid lines with a localized scan-sweep mask around the reticle hit point, staying within Quest 3's 72 Hz GPU budget.
   - *Alternative considered*: CPU `LineRenderer` per edge (too many draw calls / GC allocations on `GlobalMesh`).

3. **Reticle-localized reveal + scan sweep rather than always-on full-room wireframe**
   - *Rationale*: Drawing bright cyan/white wireframe over the entire room constantly clutters the red Terminator HUD. Instead, the reticle raycasts against MRUK anchors/mesh (or samples `EnvironmentDepth` center ray) to select the target anchor/region and animates a local grid sweep during the scan window, keeping peripheral HUD clean.

4. **Decouple `ObjectHighlight` HUD text from `ContourOutline`**
   - *Rationale*: `ObjectHighlight.SuppressOutline = true` (or disabling `ContourOutline` when the 3D grid is active) keeps `SCAN LEVEL`, `VISUAL`, `ANALYSIS`, and `ASSESS` anchored cleanly around the target's screen/world bounds without drawing the misaligned 2D silhouette.

## Risks / Trade-offs

- **[Risk] User has not run Quest 3 Room Scan (Space Setup) or denies Scene permission** → **Mitigation**: Detect missing `MRUKRoom` / `GlobalMeshAnchor` gracefully and automatically fall back to the `EnvironmentDepth` surface-fitted 3D grid (or corner brackets for living targets).
- **[Risk] `GlobalMeshAnchor` triangles are irregular/dense in some areas** → **Mitigation**: For semantic `MRUKAnchor` planes (`TABLE`, `COUCH`, `WALL_FACE`, `SCREEN`, etc.), prefer a clean regular planar grid aligned to the anchor's `PlaneRect`/`VolumeBounds` axes; use `GlobalMesh` wireframe where no semantic plane fits, or apply world-space planar grid lines on top of `GlobalMesh` so line spacing looks uniform.
- **[Risk] `GlobalMesh` vertex duplication for barycentric wireframe increases memory** → **Mitigation**: Only build/upload the mesh once per room load (lazy on Terminator activation) and use a world-space / local-space procedural grid option if vertex count exceeds threshold.
- **[Risk] Performance impact when `EnvironmentDepth` fallback runs alongside YOLO** → **Mitigation**: Keep the depth grid pass lightweight (single-pass surface normal + world-space grid `fwidth`, no multi-tap blur) and gate it only when MRUK mesh is unavailable or reticle hits a non-MRUK dynamic target.
