# minecraft-room-world Specification

## Purpose
TBD - created by archiving change minecraft-room-world. Update Purpose after archive.

## Requirements

### Requirement: Stereo 3D with depth always on
While the Minecraft filter is active, environment depth SHALL be enabled and used. Every block SHALL be rendered per eye from that eye's own position, so that the two eyes see the correct parallax and blocks visibly stand out in 3D. If anything turns depth off while the filter is active, for example another filter's overlay being destroyed after this one starts, the filter SHALL turn it back on within one frame.

#### Scenario: Blocks stand out in stereo
- **WHEN** the wearer looks at a table about 1 m away and closes one eye, then the other
- **THEN** the table blocks shift against the wall blocks behind them, and with both eyes open the table blocks are seen in front of the wall, not painted on it

#### Scenario: Depth survives filter switching
- **WHEN** the wearer switches Matrix -> Minecraft, and re-applies Minecraft several times
- **THEN** the log shows depth `enabled=True available=True` within one second each time, and blocks are never all placed on the far fallback wall

### Requirement: Room block layer from the room scan
When the headset has a room scan (Space Setup), the filter SHALL build the room's walls, floor, ceiling, door and window frames and labelled furniture as 25 cm blocks on a grid fixed to the room. These blocks SHALL stay straight and still while the wearer moves.

#### Scenario: Straight walls
- **WHEN** the wearer looks along a scanned wall while moving their head
- **THEN** the wall is a flat surface of 25 cm blocks with straight rows and no flicker or holes

#### Scenario: Furniture as blocks
- **WHEN** a scanned table is in view
- **THEN** it appears as a block stack occupying its scanned bounds, snapped to 25 cm

### Requirement: Block textures by scanned label
Each room block SHALL show a 16x16-pixel block texture chosen by its scanned label (for example floor as planks, wall as stone bricks, couch as wool, storage as chest, lamp as glowstone), tinted toward the camera colour at that place, so that the room stays recognisable. Only textures under a licence that allows use and modification (CC0) SHALL be included.

#### Scenario: Couch colour kept
- **WHEN** a brown scanned couch is in view
- **THEN** it shows a wool block texture with a brown tint

### Requirement: Live layer for people and changes
Surfaces that the live depth places nearer than the room scan by more than a distance-dependent margin, such as people, pets, or moved and new objects, SHALL be drawn as 12.5 cm cubes coloured from the camera. Inside a detected person box the cubes SHALL be larger (0.375 m by default) so a person reads as Minecraft-sized blocks. Live depth that agrees with the room scan SHALL NOT be drawn over the room blocks. Live cubes SHALL NOT be drawn outside the depth frame or where the cube centre is outside the camera picture.

#### Scenario: Person in the room
- **WHEN** a person walks in front of a scanned wall
- **THEN** the person appears as large camera-coloured cubes in front of the 25 cm wall blocks, and the wall shows no live-depth noise elsewhere

### Requirement: No outlines between cubes
Cubes in both layers SHALL have no dark outline. Cube shape SHALL come from face shading (top brightest, then front, then sides, bottom darkest) and texture only.

#### Scenario: Wall look
- **WHEN** the wearer looks at a wall
- **THEN** no dark grid lines are visible between blocks

### Requirement: Warm lamp light
Scanned lamps SHALL light nearby blocks with warm, stepped light, like Minecraft torches or glowstone.

#### Scenario: Lamp in a dim room
- **WHEN** a scanned lamp is in view in a dim room
- **THEN** the blocks near it are lit warmer and brighter than those farther away

### Requirement: Fallback without a room scan
If no room scan can be loaded, the filter SHALL draw the live depth layer only, at 25 cm cubes, and show the notice "Minecraft: set up your room (Space Setup) for a full block world".

#### Scenario: No scan
- **WHEN** the room has not been set up
- **THEN** the view is a depth-based cube world and the notice appears

### Requirement: Privacy
No camera, depth or scene data SHALL be stored or sent by the filter.

#### Scenario: Nothing leaves the headset
- **WHEN** the filter runs in a scanned room
- **THEN** no camera, depth or scene data is written to storage or sent over the network
