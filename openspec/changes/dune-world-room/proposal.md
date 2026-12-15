# Proposal

## Why

The Dune filter (a colour grade and overlay on the real picture, `dune-arrakis-filter`) and the relighting attempt on top of it (`dune-world-relight`) were tried on the headset and judged not Dune-like: stacking colour, lines and light on a low-resolution depth cannot give the films' look, which comes from real lighting and from a place. The wanted result is the kind of themed 3D world Quest offers as a home environment (a built scene rendered in real time), but tied to the real room, since the headset is worn walking and offline: walls, floor, doors and real objects must stay where they are and stay visible.

## What Changes

- **New sixth filter "Dune World"** (after Dune): a pre-built Arrakis world rendered over the passthrough, aligned with the scanned room. The existing Dune filter stays as the outdoor and walking mode; nothing in it changes.
- **Room-aligned shell** from the headset's scene data (MRUK room anchors): the real floor becomes sand at the same height, the real walls become sandstone cliff or sietch rock faces at the same places, the ceiling a rock vault. What the wearer can walk to and touch is where the virtual surface is.
- **Real things stay**: the world is drawn only where no real object is nearer than the virtual surface by a margin. Using the headset's depth, furniture, people, hands, doors and anything in front of a wall are cut out and shown as the real picture, so nothing real is hidden.
- **The world outside**: beyond the room a built desert (dunes, rock massifs, a huge low sun, dust haze, drifting sand) seen through window and door openings, with one world-fixed sun lighting the rock and sand with a normal-based shading and fog.
- **Safety rules**: the world only shows while the wearer is inside the scanned room; outside it, or without a scanned room, it fades to the plain passthrough with a notice; it fades down while walking fast and on a controller button.
- Reused: intro video, Dune music, the depth and permission handling pattern of `DuneSietch`.
- Everything procedural (terrain, rock and sky made by code and shaders) and on-device; no network.
- Out of scope: walking outdoors in the world, real-time shadows from the sun on real objects, external 3D models or textures, replacing the Dune filter, the other filters' intro videos, sound beyond the existing Dune profile, multiplayer.

## Capabilities

### New Capabilities
- `dune-world`: the room-aligned Arrakis world, the real-object cut-out, the outside desert, the safety rules, switching and frame rate.

### Modified Capabilities

## Impact

- New: `Assets/Scripts/DuneWorld.cs` (room acquisition, shell and world building, safety), pure helpers in `Assets/Scripts/Core` with tests (dune height field, safe-area test, fade logic), `Assets/Shaders/FloretWorldSurface.shader` and a sky shader, a world prefab and a sixth `FilterDefinition`, scene builder wiring, CHANGELOG and README.
- Uses MRUK (already in the project) for the scanned room; needs the scene permission the app already asks for and a scanned room (Space Setup). Without one, a notice names it.
- `dune-world-relight` is superseded by this change and not applied further; its uncommitted shader edits are left out of the repository history until the owner decides.
- Frame rate: a built scene with a few thousand triangles and cheap procedural shading; measured on the headset.
