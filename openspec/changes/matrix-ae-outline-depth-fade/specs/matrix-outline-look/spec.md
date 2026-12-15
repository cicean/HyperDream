## ADDED Requirements

### Requirement: Glowing outline skeleton over the whole view
The Matrix filter SHALL draw object edges as bright green lines over the whole field of view in both eyes, using the system passthrough edge rendering, over a dark green base that is not fully black.

#### Scenario: Outline in the periphery
- **WHEN** the Matrix filter is active and the user looks at objects near the edge of the view
- **THEN** their edges are drawn as green lines with no rectangle or seam where the camera or depth field of view ends

#### Scenario: Dark areas stay readable
- **WHEN** the user looks at a dark part of the room
- **THEN** faint tone and edge lines remain visible instead of flat black

### Requirement: Contour glow
The picture-based contour lines SHALL carry a soft glow made from a second, wider sample in the same pass.

#### Scenario: Glow without extra passes
- **WHEN** contour lines are drawn
- **THEN** they show a soft halo and no extra render pass or blur is used

### Requirement: Rain fades at depth edges
The surface rain and the depth-based base dimming SHALL fade out where the measured depth jumps (object edges), with a tunable strength.

#### Scenario: Turning the head near an object edge
- **WHEN** the head turns with an object edge in view
- **THEN** no rain is drawn on the background just outside the object edge, and the edge itself is marked by the outline

#### Scenario: Fade disabled
- **WHEN** tune.json sets the edge fade strength to 0
- **THEN** the rain is drawn as before this change

### Requirement: No box at the depth field-of-view border
Everything driven by depth (rain, base dimming, depth lines) SHALL fade to nothing near the border of the depth field of view.

#### Scenario: Looking across the depth border
- **WHEN** a surface moves from inside to outside the depth field of view
- **THEN** the rain fades smoothly and the view shows no visible rectangle

### Requirement: Rain identity kept
By default the surface rain, tone dots and stipple SHALL still be drawn on surfaces away from edges and borders, and all new strengths SHALL be adjustable through tune.json.

#### Scenario: Rain on a flat wall
- **WHEN** the user looks at a flat wall inside the depth field of view
- **THEN** falling code is drawn on it as before
