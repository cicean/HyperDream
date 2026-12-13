## Context

Outlines are 2D contours on a fixed-distance plane (`PersonDetector`, `ObjectHighlight`, `ContourTracer`), while Quest passthrough is stereo. A wrong distance produces a different offset in each eye. A previous single-depth trial on a mug fixed one eye and left the other off, and was rolled back. The user has an existing Room scan; large objects are expected to appear in it as walls, furniture or volumes. Contour/crop edge-fitting work is already in the tree and is kept.

## Goals / Non-Goals

**Goals:**
- Large objects (refrigerator, cabinet, large box, table) are stable and edge-fitted in both eyes using Room geometry.
- Medium/small objects fit when possible and are hidden when not.
- One simple outer contour per object.

**Non-Goals:**
- Faces and human bodies, new models, new filters.
- Rescanning the room or modifying the scan.
- Perfect fit for small objects.

## Decisions

- **Distance source**: Room scan for large objects. Alternatives: live depth API (small-object coverage but untested cost) and single measured depth (already failed per eye). Live depth is a later option, not part of this change.
- **Per-eye placement**: project the same 3D outline into each eye using that eye's pose, rather than one shared plane, so distance error does not appear as a different offset per eye. Preferred over a shared plane because the trial showed per-eye divergence.
- **Size tiers**: estimate physical size from the contour and the Room distance; use thresholds on size and on contour area. The exact thresholds are tuned on device.
- **Simple contours**: merge to the single outer contour and drop fragments below the area threshold. Preferred over splitting by part, per the user's request.
- **Permission**: spatial permission is granted only for the trial, then revoked and verified.

## Risks / Trade-offs

- [Room scan is stale or lacks the object] -> report it and ask the user to update; do not guess.
- [Small objects miss the scan] -> best-effort fit and hide on low trust.
- [Scene API cost or permission friction] -> measure frame time against the previous build; roll back on regression.
- [Per-eye pose is not exposed by the camera API] -> fall back to a calibrated eye offset; if this fails, stop and report.

## Migration Plan

Use a development APK; compare against the accepted APK hash `07c1e1a7e30f4cb078b2747b57cd9436b385a274b93be07c0655c3272f74d721`. Roll back to it if either eye does not improve, then verify permission denied and tuning files absent.

## Open Questions

- Can the Room scan be read through the current SDK version without extra setup?
- Is a per-eye camera pose available, or must a fixed IPD offset be used?
