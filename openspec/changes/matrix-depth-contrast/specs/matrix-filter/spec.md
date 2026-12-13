## ADDED Requirements

### Requirement: Code covers the whole view, floor and ceiling included
The Matrix filter SHALL draw its surface code, contour lines and stipple in every view direction, including straight up and straight down. It SHALL NOT fade the overlay out by view pitch. Near the zenith and the nadir there SHALL be no visible pole artefact: no pinwheel, no tear and no cell grid stretched towards a point.

#### Scenario: Looking at the ceiling
- **WHEN** the wearer looks straight up at the ceiling in a lit room with depth available
- **THEN** the ceiling carries code and lines like a wall does, and there is no dark round area in the middle of the view

#### Scenario: Looking at the floor
- **WHEN** the wearer looks straight down at the floor
- **THEN** the floor carries streaks along the depth direction up to the wearer's feet, with no dark disc and no pinwheel pattern

### Requirement: Depth through contrast
The code SHALL read as sparse, bright strands on a dark base rather than an even covering. Most of a surface between strands SHALL be dark. Strands SHALL differ clearly in brightness, from barely visible to bright. The real green-graded view SHALL stay visible under the code but dimmed, so the code stands out. The dimming SHALL be tunable, and the scene SHALL NOT be blacked out completely.

#### Scenario: A plain wall
- **WHEN** the wearer faces a plain lit wall at about 2 m
- **THEN** visibly less than half of the wall area carries lit code, with dark gaps between strands, and strands of clearly different brightness are side by side

#### Scenario: The room is still recognisable
- **WHEN** the filter has been active for 5 seconds in a furnished room
- **THEN** the furniture and doors can still be made out under the code

### Requirement: Distance fog and scale
Code, lines and stipple SHALL dim towards black with distance from the wearer, with a tunable start and end distance. Near code SHALL be bolder and brighter, and near stream heads SHALL carry a soft glow. Far code SHALL be finer and dimmer. The result SHALL make near and far surfaces clearly distinguishable by brightness alone.

#### Scenario: Corridor or long room
- **WHEN** the wearer looks along a room or corridor at least 4 m long
- **THEN** the far end is clearly darker and finer than the near walls, and code near the wearer is the brightest in view

### Requirement: No moire on grazing or curved surfaces
Code on surfaces seen at a grazing angle or on curved surfaces, such as the floor, a sofa or a bed, SHALL NOT form swirl or ring moire patterns. Where a glyph cell would cover fewer than about 3 screen pixels along either screen direction, the code there SHALL fade to a smooth, dim tone instead of aliasing.

#### Scenario: Sofa and floor
- **WHEN** the wearer looks at a sofa and the floor in front of it from standing height
- **THEN** no concentric rings or swirl patterns appear. Code is either readable or fades smoothly.

### Requirement: Soft floating specks
The floating specks in the air SHALL be soft and blurred, like out-of-focus light, and their size and blur SHALL follow their distance from the wearer. They SHALL NOT be drawn as hard-edged solid discs, and SHALL stay sparse.

#### Scenario: Specks near the wearer
- **WHEN** the filter is active and specks are switched on
- **THEN** the specks look like soft glowing blurs, with the nearer ones larger and softer, and none of them has a sharp edge
