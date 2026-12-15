# Proposal

> Superseded by `dune-world-room` (the relight approach was tried on the headset and judged not Dune-like). Left unapplied; its uncommitted shader edits are not in the repository.

## Why

The Dune filter as built (`dune-arrakis-filter`) is a colour grade with carved decoration on top of the real picture. After wearing it the feeling is flat: the films' look comes from light (a low, huge, warm sun, long shadows, lit and shaded faces of the same surface), which a colour ramp cannot give. Replacing the world with a virtual desert was considered and rejected: the headset is worn offline, outdoors and while walking, so roads, walls, steps, people and vehicles must stay readable at all times. The filter has to stay tied to the real world.

## What Changes

- **Relight, not replace.** The real passthrough picture stays underneath everywhere. From the headset's depth (already read by `DuneSietch`) the overlay computes each surface's orientation and lights it with one fixed, low, warm sun: faces toward the sun turn gold, faces away turn deep brown, with a floor on how dark anything may become. This replaces the flat grade as the main source of the Dune feeling.
- **Long soft shadows** by marching from each surface point toward the sun through the depth image (a few taps), so furniture, people and wall corners cast shadows on the floor and walls.
- **Floor and road as sand**: floor-facing surfaces get a sand tint and fine ripple relief under the same sun; step edges, curbs and floor changes get a bright edge line so the way stays readable.
- **Rim light on everything near** (inside about 4 m, not planar: people, furniture, bags, poles): a warm outline from depth edges and grazing angles, so near objects never sink into the scene.
- **Arrakis sky**: only where the view is above the horizon, depth is invalid and the picture is bright (sky, far outdoors), the picture is replaced by an Arrakis panorama (huge low sun, dust haze, distant dune ridges, a rock massif), world-fixed, with a share of the real picture's detail kept.
- **Walking mode**: while the head moves faster than walking pace, decoration (carving, sand streaks, sky detail) fades down and only the safety layers (floor edges, rim light, relight) stay at full strength; they come back when the wearer stops.
- Existing pieces stay: intro video and sound, grade, carved sietch surfaces, dust, sand, costume. The intro (switch-in video) pattern is expected to be reused for Matrix and Terminator later; not in this change.
- Everything procedural and on-device, no network.
- Out of scope: replacing the passthrough with a virtual environment, MRUK room mesh (this change works from depth only; MRUK is a possible follow-up), shadows from real light sources, meshes or textures from outside, Giedi Prime and other looks, the intro videos of the other filters.

## Capabilities

### New Capabilities
- `dune-relight`: fixed-sun relighting from depth, screen-space shadows, floor as sand with readable edges, rim light on near objects, Arrakis sky replacement, walking mode, the safety floor (nothing hidden), frame rate and privacy.

### Modified Capabilities

## Impact

- `Assets/Shaders/FloretDuneSietch.shader` (new relight, shadow, floor, rim, sky functions and a walking-strength property); `Assets/Scripts/DuneSietch.cs` (head speed, sun direction, new tuning keys); `Assets/Scripts/Core` (pure helpers for the sun direction and walking strength, with tests); `Assets/Editor/FloretSceneBuilder.cs` (defaults); CHANGELOG and README.
- Frame rate: the Dune filter already runs near 40 of 72 fps on the headset with the carving, sand and dust; the shadow march and sky are new cost, so this change has to include the measurement and the levers.
- No new permissions, no new packages, nothing leaves the device.
