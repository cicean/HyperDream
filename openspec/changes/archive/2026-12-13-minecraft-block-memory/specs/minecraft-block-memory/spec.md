## ADDED Requirements

### Requirement: Blocks persist in world space
With `blockMemory` on, surfaces seen by the live depth SHALL be stored as blocks in a world-anchored volume around the wearer and SHALL stay drawn at the same world position after they leave the depth and camera frames. No rectangular boundary of the camera or depth frame SHALL be visible while the wearer turns their head.

#### Scenario: Turning the head past the fridge
- **WHEN** the wearer looks at the fridge, then turns their head 360 degrees indoors and looks back
- **THEN** the fridge blocks stay in place throughout, and no sliding rectangle shows the fridge inside it and the wall outside it

#### Scenario: Walking within the room
- **WHEN** the wearer walks several metres so the volume re-centres
- **THEN** blocks already seen stay at the same world positions and do not jump

### Requirement: Changed scenes update
A stored block SHALL be removed when several new depth frames see through it, and new surfaces SHALL appear as blocks once seen.

#### Scenario: Object moved away
- **WHEN** a chair is moved out of view and the wearer looks at its old place
- **THEN** the chair's blocks disappear within a few seconds and the floor behind is drawn

### Requirement: People leave no blocks
Depth inside detected person boxes SHALL NOT be written into the volume.

#### Scenario: Person walks past
- **WHEN** a person walks across the room in front of the wearer
- **THEN** no lasting blocks remain in the air along their path after they have gone

### Requirement: Real 3D cubes in stereo
Stored blocks SHALL be drawn as 3D cubes per eye, with correct parallax between the eyes and visible side faces when seen at an angle, using the existing palette and face shading.

#### Scenario: Looking at a table edge at an angle
- **WHEN** the wearer looks at a table edge from the side
- **THEN** both the top and side faces of the edge blocks are visible, and the blocks appear at the correct depth in stereo

### Requirement: Voxel ambient occlusion
With `voxelAO` on, block faces SHALL be darkened near corners and edges where neighbouring blocks are occupied. With `voxelAO` off, faces SHALL use face shading only.

#### Scenario: Corner of the room
- **WHEN** the wearer looks at the corner where two walls meet the floor
- **THEN** the faces near the corner are visibly darker with `voxelAO: 1` than with `voxelAO: 0`

### Requirement: Seeding from the room scan
When a room scan is present, the volume SHALL be filled with the room blocks at start-up, aligned to the room grid, so memory blocks and room blocks line up.

#### Scenario: Start-up with a scan
- **WHEN** the filter starts in a scanned room
- **THEN** walls, floor and scanned furniture are present before the wearer has looked at them, and live blocks line up with the room blocks

### Requirement: Optional stereo colour
With `stereoColour` on, a block's colour SHALL come from whichever passthrough camera sees it nearer its picture centre. With it off, only one camera SHALL be used.

#### Scenario: Block at one camera's edge
- **WHEN** a block is at the edge of the left camera's picture but well inside the right camera's
- **THEN** with `stereoColour: 1` its colour comes from the right camera and matches its neighbours

### Requirement: Live switches and fallback
`blockMemory`, `voxelAO`, `stereoColour`, `voxelSize` and `memoryForget` SHALL be changeable live through tune.json. `blockMemory: 0` SHALL restore the previous per-pixel live layer.

#### Scenario: Memory switched off
- **WHEN** tune.json sets `blockMemory` to 0 while the filter runs
- **THEN** the live layer returns to per-pixel cubes from the current depth frame, without restarting the app
