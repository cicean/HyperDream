## ADDED Requirements

### Requirement: Stereo 3D with depth always on
While the Minecraft filter is active, environment depth SHALL be enabled and used. Every block SHALL be rendered per eye from that eye's own position, so that blocks visibly stand out in 3D. If anything turns depth off while the filter is active, the filter SHALL turn it back on within one frame.

#### Scenario: Blocks stand out in stereo
- **WHEN** the wearer looks at a table about 1 m away and closes one eye, then the other
- **THEN** the table blocks shift against the blocks behind them

#### Scenario: Depth survives filter switching
- **WHEN** the wearer switches Matrix -> Minecraft several times
- **THEN** depth is on again within one second each time

### Requirement: One block world from live depth
The filter SHALL build every near block from live environment depth alone, on a cube grid fixed to the world. It SHALL NOT need or use a room scan, and SHALL NOT keep blocks from earlier frames.

#### Scenario: No room scan
- **WHEN** the filter runs where no room has been set up
- **THEN** the view is a block world, with no notice asking for room setup

#### Scenario: One kind of block on one object
- **WHEN** a fridge, a kitchen island and the floor are in view
- **THEN** each is drawn with one block size and one colour rule over its whole surface, with no straight cut between differently drawn parts

#### Scenario: Blocks stay put
- **WHEN** the wearer turns their head while looking at a still object
- **THEN** the object's blocks stay fixed to the object and do not slide with the head

#### Scenario: Nothing left behind
- **WHEN** a person walks through the view and leaves
- **THEN** no blocks remain where the person was

### Requirement: Real colour per block face
Each block face SHALL show one colour taken from the camera at that place, averaged over the face and reduced to a small number of steps per channel. Texture SHALL change only how light or dark the colour is, never its hue.

#### Scenario: Floor keeps its colour
- **WHEN** a brown wooden floor is in view
- **THEN** its blocks are brown like the real floor, not the colour of a texture

#### Scenario: Not a pasted photo
- **WHEN** a patterned object is in view
- **THEN** each block face is one flat colour with pixel grain, and no camera detail is visible inside a face

### Requirement: Neutral pixel grain
Block faces SHALL carry a 16x16-pixel light/dark grain with sharp pixels. Only textures under a licence that allows use and modification (CC0) SHALL be included.

#### Scenario: Grain visible up close
- **WHEN** the wearer looks at a block 0.5 m away
- **THEN** square pixels of lighter and darker shade are visible on its faces

### Requirement: Shape from face shading
Cube shape SHALL come from face shading: top brightest, then front, then sides, bottom darkest.

#### Scenario: Stepped surface
- **WHEN** the wearer looks at a table edge
- **THEN** top faces are visibly lighter than side faces of the same colour

### Requirement: Far view as block cells
Where depth is missing or beyond the far distance, the filter SHALL draw cells fixed in world direction, coloured by the same rule as near blocks. The sky SHALL be drawn the same way.

#### Scenario: Far wall and sky
- **WHEN** the wearer looks at something farther than the far distance, or at the sky
- **THEN** it is drawn as block cells in its real colours, and the cells do not move when the head turns

### Requirement: Whole view covered
While the filter is active, every part of the view SHALL be drawn as blocks or far cells. No raw passthrough, base texture or empty area SHALL show.

#### Scenario: Looking around
- **WHEN** the wearer looks at the floor, the ceiling and each wall in turn
- **THEN** no round patch, hole or unstyled area appears

### Requirement: Privacy
No camera or depth data SHALL be stored or sent by the filter.

#### Scenario: Nothing leaves the headset
- **WHEN** the filter runs
- **THEN** no camera or depth data is written to storage or sent over the network
