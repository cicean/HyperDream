## Context

Today the Minecraft filter (change `minecraft-world-filter`) draws an inside-out 2 m sphere around the head. Each pixel's ray is scaled by the live Depth API value, snapped to a room-fixed voxel grid (`_Voxel` 0.06 m), and the hit cube face is shaded and coloured from the passthrough camera. Dark edges (`_EdgeDark` 0.6) outline every cube. Anything without depth sits on a flat wall at 4.5 m.

Headset captures (12-13) at 6 / 12.5 / 25 cm cubes, all with depth confirmed on (`enabled=True available=True`):
- 6 cm: walls become a fine grid, like tiles.
- 25 cm: reads as Minecraft, but silhouettes tear.

The wearer has a Space Setup room on the device. `com.meta.xr.mrutilitykit` 209 is already in the manifest but unused.

Decisions already made with the user:
- People stay camera-coloured cubes.
- Block textures come from a CC0 pack, tinted by the camera.
- Room layer 25 cm, live layer 12.5 cm.
- No outlines.

## Goals / Non-Goals

**Goals:**
- Stable, straight-edged 25 cm block walls, floor, ceiling and furniture from the room scan.
- Block textures chosen by scanned label, so the room reads as Minecraft blocks, while the camera tint keeps it recognisable as the user's room.
- Live 12.5 cm cubes for what the scan does not contain (people, moved objects).
- Warm lamp light.
- Graceful fallback without a scan.

**Non-Goals:**
- Steve-like avatars or body tracking for people (later change).
- Re-scanning or editing the room in-app.
- Mojang textures (copyright).
- AI or ML style transfer (too slow on Quest 3, and unstable frame to frame).

## Decisions

### 0. Depth always on, stereo per eye

The sphere shader already traces from each eye's own position (`_WorldSpaceCameraPos`) and per-eye depth reprojection. The room mesh is real geometry, so it is stereo by itself.

The 3D feel was weak mainly because 6 cm camera-coloured cubes look almost like the real surface. 25 cm blocks with face shading make the relief visible.

`MinecraftWorld` will re-enable depth every frame while it lives, as `MatrixRain` does, so that another overlay's `OnDestroy` cannot leave it off.

### 1. Room layer as a mesh built from MRUK anchors, not a shader voxel lookup

At start, load the scene with `MRUK.Instance.LoadSceneFromDevice()`. For each anchor of the current room:
- Plane anchors (FLOOR, CEILING, WALL_FACE, DOOR_FRAME, WINDOW_FRAME, WALL_ART) become slabs one block thick, snapped outward to the 25 cm grid.
- Volume anchors (TABLE, COUCH, BED, STORAGE, SCREEN, LAMP, PLANT, OTHER) become box stacks: bounds snapped to the grid, with the top face at the snapped height.

Emit one combined mesh, with per-face UVs into a texture atlas and the label in a vertex channel. Render it with a new pass before the sphere, writing depth.

- Why: exact, flat, never flickers, cheap. One draw call, and the geometry is computed once.
- Alternative considered: voxelise the MRUK global mesh in a 3D texture and ray-march it. This captures irregular shapes but is heavier, noisier and harder to texture by label. It may come later for OTHER-only rooms.

### 2. Live layer composition

The sphere shader keeps today's depth path at `_Voxel` 0.125. Per pixel it compares the live depth with the room-layer depth already in the depth buffer (rendered first):
- If the live surface is nearer than the room surface by more than about one live cube (`_LiveMargin`, default 0.15 m), draw the live cube.
- Otherwise discard and let the room block show.

This keeps people and new objects, and hides depth noise on the walls.

- Alternative considered: use only the room layer. Rejected, because people would vanish.

### 3. Label to block table

| Label | Block |
| --- | --- |
| FLOOR | oak planks |
| WALL_FACE | stone bricks / smooth stone |
| CEILING | oak log (top) |
| TABLE | crafting-table top, planks sides |
| COUCH | wool (camera-tinted) |
| BED | bed / wool |
| STORAGE | chest |
| SCREEN | black glass |
| WINDOW_FRAME | glass (passthrough shows through) |
| DOOR_FRAME | door |
| LAMP | glowstone |
| PLANT | leaves |
| OTHER | cobblestone |

The table lives in one ScriptableObject, so it can be tuned without code.

### 4. Textures and tint

- One atlas of 16x16 CC0 textures. Candidates: Auseawesome/Minecraft-Textures (CC0) and the OpenGameArt 16x16 Block Texture Set (CC0).
- Point sampling.
- The final colour is `lerp(texture, texture * cameraColour / textureMean, _Tint)`, with `_Tint` defaulting to about 0.5, so the brown couch stays brown wool.
- Face shading stays at top 1.0 / z 0.8 / x 0.6 / bottom 0.5.

### 5. No outlines

Set `_EdgeDark` to 1 and remove the edge term. Cube shape comes only from face shading and texture.

### 6. Lamp light

For each LAMP anchor (and very bright camera regions, as today), add a warm point light term in the room shader, stepped into about six levels like Minecraft light. The shader handles a maximum of 4 lights.

### 7. Fallback

- If loading fails or there is no room scan, do not draw the room layer and run the live layer at 25 cm, so it is consistent with the room look.
- Show the toast "Minecraft: set up your room (Space Setup) for a full block world".

## Deviations found on the headset

These replace the values above where they differ:

- Live margin is `0.2 m + 0.1 m per metre of distance` (`liveMargin`, `liveMarginPerM`), not a flat 0.15 m, to stop live cubes flickering on far walls.
- Room textures are scaled by `_TexMetres` so one texture tile matches one block.
- With the room layer on, live cubes are drawn only inside the depth frame, and a whole cube is discarded if its centre is outside the camera picture. This removes most of the sliding rectangle, but not all of it (follow-up: minecraft-block-memory).
- People: person detection is on. Inside a detected person box the live cubes use `personVoxel` 0.375 m, so a person reads as large blocks. Elsewhere live cubes stay 12.5 cm.
- `noScan: 1` in tune.json forces the no-scan fallback for testing.
- Room `_Tint` default is 0.25, not 0.5. At 0.5 the textures were washed out by the camera colour.
- Measured frame rate is 45-60 fps (GPU about 89%) while casting to a phone, below the 66 fps target. The target moves to minecraft-block-memory 7.5.

## Risks / Trade-offs

- [Scan out of date: a moved couch] → The live layer still draws real objects in front. A stale block where nothing is now remains visible. A "Rescan" hint is out of scope.
- [Scan alignment error of a few cm] → 25 cm snapping hides it. `_LiveMargin` prevents live cubes from z-fighting walls.
- [MRUK with the Unity OpenXR Meta path (`com.unity.xr.meta-openxr`) instead of the OVR-only path] → Spike task first. If MRUK cannot load the scene, fall back to the AR Foundation plane and bounding-box subsystems (`ARPlaneManager`, `ARBoundingBoxManager`) for the same labels.
  - Spike result: MRUK 209 `LoadSceneFromDevice` loads the room on the Quest 3 in this setup (37 anchors, 2533 blocks at 25 cm), so the AR Foundation fallback is not needed.
- [Silhouette tearing of live cubes at 12.5 cm] → The existing five-tap median filter. Live cubes cover only people and objects, so tearing is limited to them.
- [Texture licensing] → CC0 only, with the licence note committed next to the atlas.
- [Performance] → One mesh of about 2-5k quads plus the existing sphere. Measure against the 66 fps floor.

## Open Questions

- Should the windows show the real outdoors through glass (passthrough), or a Minecraft sky? Default: glass over the camera colour.
- Should the floor texture be oak planks or matched to the camera (stone for tile, planks for wood)? Default: planks.
