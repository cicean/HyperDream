## Why

The Matrix filter keeps the surface rain but its base view is a flat, nearly black green passthrough, so rooms read as dead black and rain near object edges looks like it floats off the object when the head turns (depth lags the system passthrough). The reference video (After Effects, "dark green tint + inverted Find Edges + glow") gets a readable glowing outline skeleton instead. We want that look live on Quest 3 without losing the rain, which is the filter's identity.

## What Changes

- Turn on the system passthrough edge rendering for Matrix in bright green (full field of view, both eyes, no lag, no frame) as the main outline.
- Make the base passthrough dark green but not dead black (milder shadow cut), so the room keeps faint tone.
- Add a cheap glow to the shader's picture-based contour lines (narrow plus wide sample, one pass).
- Fade the surface rain and the depth-based base dimming out where depth jumps (object edges) and towards the edge of the depth field of view, so rain stays on surfaces and no box appears.
- Keep the surface rain, tone dots and stipple as they are by default. All new strengths are live-tunable through tune.json.
- Not in scope: replacing the passthrough with the camera image, new people/face handling, other filters.

## Capabilities

### New Capabilities
- `matrix-outline-look`: the Matrix filter's glowing green outline skeleton over a dark green base, and the rain fade at depth edges and at the depth field-of-view border.

### Modified Capabilities

## Impact

- `Assets/Filters/Matrix.asset` (edge rendering on, edge colour).
- `Assets/Shaders/HyperDreamMatrixRain.shader` (contour glow, depth-edge and depth-border fade).
- `Assets/Scripts/MatrixRain.cs` (new tune.json keys), `Assets/Scripts/FilterController.cs` (edge tuning for Matrix already supported).
- On-device frame rate must stay at the current Matrix level.
