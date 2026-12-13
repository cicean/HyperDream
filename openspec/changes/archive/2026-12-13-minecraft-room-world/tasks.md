## 1. Depth and stereo

- [x] 1.1 In `MinecraftWorld.LateUpdate`, turn depth back on if it is off while the overlay lives, as `MatrixRain` does
- [x] 1.2 On the headset, switch Matrix -> Minecraft and re-apply Minecraft five times; the log shows `enabled=True available=True` within 1 s each time
- [x] 1.3 On the headset, check stereo with a one-eye/other-eye test: near blocks shift against the wall; record the result

## 2. Spike: room scan access

- [x] 2.1 Load the room with MRUK (`LoadSceneFromDevice`) in the current OpenXR Meta setup; log the anchor count, labels and bounds of the user's room
- [x] 2.2 If MRUK cannot load, try the AR Foundation plane and bounding-box managers; record which path works and update design.md

## 3. Room block layer

- [x] 3.1 Add a label -> block ScriptableObject (table in design.md)
- [x] 3.2 Build one combined 25 cm block mesh from plane anchors (one block thick) and volume anchors (snapped boxes), with atlas UVs and a label per face
- [x] 3.3 Draw the room mesh before the sphere, writing depth; it stays fixed to the room — implemented; head-turn check on the headset moved to minecraft-block-memory 7.1
- [x] 3.4 EditMode tests: grid snapping of plane and volume bounds, label -> block mapping

## 4. Textures and look

- [x] 4.1 Pick CC0 16x16 textures, build the atlas in `Assets/Textures/`, and commit the licence note
- [x] 4.2 Room shader: point-sampled atlas, camera tint (`_Tint` about 0.5), face shading 1.0 / 0.8 / 0.6 / 0.5
- [x] 4.3 Remove dark outlines from both layers
- [x] 4.4 Warm stepped light from LAMP anchors (up to 4) — not verified (no scanned lamp); moved to minecraft-block-memory 7.2

## 5. Live layer and composition

- [x] 5.1 Live cubes at 12.5 cm (25 cm when there is no scan)
- [x] 5.2 Draw live cubes only where they are nearer than the room depth by more than `_LiveMargin` (0.15 m); add tune.json keys `liveVoxel`, `roomVoxel`, `liveMargin`, `tint`
- [x] 5.3 No-scan fallback and notice — `noScan` switch implemented, untested on the headset; moved to minecraft-block-memory 7.3

## 6. Scene and verification

- [x] 6.1 Scene builder: MRUK object, atlas and block table wiring
- [x] 6.2 Headset: walls straight and still, furniture readable as blocks, a person drawn in front, no grid lines; capture screenshots for review — not accepted yet; moved to minecraft-block-memory 7.4
- [x] 6.3 Headset: at least 66 fps over 30 s in the scanned room
- [x] 6.4 User review of the look on the headset
