# Spec Delta

## Purpose

Defines the "Dune" filter: the real world seen as Denis Villeneuve's Arrakis, with a warm hazy ochre grade, carved sandstone sietch surfaces, wind-blown sand outside and dust inside, and people dressed in desert retro-futurist costume.

## ADDED Requirements

### Requirement: Arrakis colour grade
When the Dune filter is active, the whole picture SHALL be redrawn through a warm luminance ramp: near black-brown shadows (not pure black), ochre mid tones and cream-gold highlights, with at most a faint trace of the real hue kept. The grade SHALL add a soft warm haze that grows with distance, a dark vignette and fine film grain. No saturated or neon colour SHALL appear.

#### Scenario: Colourful room
- **WHEN** the wearer looks at a room with a red sofa and a green plant
- **THEN** both read as tones of the same ochre and brown family, with the sofa and plant only slightly different in tint from the wall

#### Scenario: Bright window
- **WHEN** the wearer looks toward a bright window
- **THEN** the window area reads as a pale cream-gold glow, and distant parts of the room are hazier than near ones

### Requirement: Full view, one picture
The grade SHALL cover the whole field of view at all times as one continuous picture: no region showing the unfiltered passthrough and no visible frame where the camera picture ends. Grade, haze and grain SHALL match inside and outside the camera's picture.

#### Scenario: Turning the head quickly
- **WHEN** the wearer turns their head quickly
- **THEN** the whole view stays in the Arrakis grade with no unfiltered strip at the edge

### Requirement: Carved sietch surfaces
While depth is available, ceilings SHALL be drawn as a coffered grid of recessed panels and walls as carved panels, each panel bearing rows of small wedge-like glyphs. The pattern SHALL be fixed to the room (it stays on the same part of the surface when the head moves) and its panels SHALL have a real-world size, so they look smaller with distance.

#### Scenario: Ceiling above the wearer
- **WHEN** the wearer looks up at a flat ceiling
- **THEN** it shows a coffered grid of recessed panels with glyph rows, not a flat colour

#### Scenario: Walking along a wall
- **WHEN** the wearer walks along a wall
- **THEN** the carved panels stay on the wall and pass by at the wearer's walking pace

### Requirement: Carved, not glowing
The carved pattern SHALL read as relief cut into stone: panel edges and glyph lines are shaded from the surface's direction against a fixed light direction (one lit lip, one dark side), and the pattern darkens or lightens the picture beneath it. The carved layer SHALL NOT add self-lit glowing lines.

#### Scenario: Relief reading
- **WHEN** the wearer looks at a carved wall from an angle
- **THEN** each glyph line shows a lit edge and a shaded edge and the wall's real brightness variations stay visible beneath

### Requirement: Weak surfaces stay quiet
Where depth is noisy, thin, too far (beyond about 4.5 m) or at a grazing angle, the carved pattern SHALL fade out and the surface SHALL show only the graded real picture, so furniture, people and clutter are not covered by false carvings.

#### Scenario: Armchair in the room
- **WHEN** the wearer looks at an armchair in front of a wall
- **THEN** the wall is carved and the armchair keeps its real, graded look without carved panels on it

### Requirement: Lamp pools
The scene SHALL be lit as if by a few low warm lamps: brightness on carved surfaces SHALL fall off quickly with distance from the brightest parts of the real picture, leaving deep brown shadow between them, with a slow faint flicker.

#### Scenario: One lamp in a dark room
- **WHEN** the wearer looks at a room lit by a single lamp
- **THEN** the carved panels near the lamp are bright cream-gold and those far away fall into deep shadow

### Requirement: Wind sand outside
Outside the depth range and beyond windows and doors, the view SHALL carry wind-blown sand: stretched grains travelling along one fixed wind direction in the world, closer grains larger and faster, farther grains finer and fainter, plus a slowly drifting warm haze. The flow SHALL be fixed to the world, not to the head.

#### Scenario: Looking out of a window
- **WHEN** the wearer looks through a window at the outdoors
- **THEN** sand streaks flow across the window area in one consistent direction

#### Scenario: Turning the head
- **WHEN** the wearer turns their head while looking outdoors
- **THEN** the wind keeps its world direction and the view sweeps across it

### Requirement: Calm interior
Where depth shows a surface within range (indoors), the filter SHALL NOT draw flowing sand streaks or a sand haze curtain; it SHALL show only a sparse set of slow, fine dust motes in the air.

#### Scenario: Standing in the room
- **WHEN** the wearer stands in a closed room looking at its walls
- **THEN** no sand streaks cross the walls and only a few slow fine motes drift in the air

### Requirement: Costume hood and veil
On a detected person whose face is found by the pose model, the filter SHALL draw a hood above and around the head and a hanging chain veil across the lower face (several gold chains with beads from ear to ear, and a few strands falling to the chest), leaving the eyes visible. The chains SHALL sway with a damped spring when the person moves.

#### Scenario: Person facing the wearer
- **WHEN** a person stands in view facing the wearer
- **THEN** a hood frames the head and gold chains cross the lower face below the eyes

#### Scenario: Person walking
- **WHEN** the person walks across the view
- **THEN** the chains sway and trail slightly behind the face, and the eyes stay uncovered

### Requirement: Costume gold trim
On a detected person the filter SHALL draw a gold line along the traced contour of the body and the hood edge. The line SHALL be steady (not shaking for a still person) and follow a moving person with at most the detection delay.

#### Scenario: Still person
- **WHEN** a person stands still for 3 seconds
- **THEN** the gold contour stays steady without visible jitter

### Requirement: Faint linen texture
Inside the person's silhouette the filter MAY draw a faint woven linen and fold texture in the grade's palette, strength-limited and with a soft edge, so that where the silhouette lags a moving person the texture does not read as a separate shape. The texture SHALL be adjustable and switchable off without affecting the hood, veil and trim.

#### Scenario: Texture off
- **WHEN** the linen strength is set to zero
- **THEN** the hood, veil and gold trim are drawn as before and nothing is drawn inside the silhouette

### Requirement: Costume limits
The costume SHALL appear only on people the detector finds inside the camera's picture, and SHALL NOT draw shapes beyond the person's silhouette except the hood and veil. People with no found face SHALL receive the gold trim and texture only.

#### Scenario: Person turned away
- **WHEN** a person stands with their back to the wearer so no face is found
- **THEN** they show the gold contour trim, and no veil is drawn

### Requirement: Entering effect
Switching to the Dune filter SHALL bring the look in over about 2.5 seconds as a haze and sand wash that covers the view from the real graded picture to the full look.

#### Scenario: Switching in
- **WHEN** the wearer switches to the Dune filter
- **THEN** within about 2.5 seconds the view moves from the previous look to the full Arrakis look without a hard cut

### Requirement: Entering intro
On each switch to the Dune filter, before the reveal, the filter SHALL play a short intro of about 4 seconds: a procedural sandworm mouth bursting from dunes toward the viewer in a cream haze (about 2 s), then a title card (about 2 s) with the text `DUNE FILTER` and `FOR QUEST 3`, no date and no studio marks, and then move into the entering effect. The intro SHALL be drawn as a full-field overlay with no visible frame, SHALL play once per switch, SHALL be skippable with the switch button, and SHALL be disabled by the tuning key `intro` set to 0. The intro SHALL be the supplied intro video filling the whole field of view (head locked) when the video asset exists, and a procedural worm burst and title card otherwise. Its sound SHALL be the intro soundtrack when `Assets/Audio/DuneIntro.wav` exists and a synthesised rumble and swell otherwise.

#### Scenario: Switching in
- **WHEN** the wearer switches to the Dune filter with the intro enabled
- **THEN** the intro (the video, or the procedural worm burst and title card) plays, and the Arrakis look then fades in

#### Scenario: Skipping
- **WHEN** the wearer presses the switch button during the intro
- **THEN** the intro ends at once and the next filter is selected as usual, without the Dune look flashing

#### Scenario: Assets missing
- **WHEN** the video or `DuneIntro.wav` is not present
- **THEN** the procedural intro or the synthesised sound plays instead and no error is shown

### Requirement: Dune music
While the Dune filter is active its ambient sound SHALL be an original synthesised low drone with a slow chant-like vocal pad, looping without a click, obeying the existing mute and master volume.

#### Scenario: Looping
- **WHEN** the music reaches its end
- **THEN** it continues without an audible gap or click

### Requirement: Depth unavailable
While environment depth is not ready or its permission is missing, the filter SHALL still show the Arrakis grade, haze and grain, SHALL NOT draw carved surfaces or sand streaks, and SHALL show a notice naming the reason (permission, unsupported device or waiting), repeated until depth is ready.

#### Scenario: Permission missing
- **WHEN** the scene permission has not been granted
- **THEN** the view shows the grade only and a notice says that depth is needed for the carved walls and sand

### Requirement: Filter order and switching
The Dune filter SHALL be the fifth filter in the cycle (HUD, Matrix, Minecraft, Cuphead, Dune), reached with the existing switch button, after which the cycle wraps to the first filter.

#### Scenario: Cycle
- **WHEN** the wearer presses the switch button while Cuphead is active
- **THEN** Dune becomes active; pressing it again returns to HUD

### Requirement: Frame rate and privacy
The filter SHALL hold at least 66 frames per second on a Quest 3. The camera picture and depth SHALL be used only on the GPU and by the existing on-device detector; nothing SHALL be stored or sent, and the filter SHALL NOT require any permission beyond those already used by the other filters.

#### Scenario: Frame rate
- **WHEN** the Dune filter has been active for 30 seconds with a person in view
- **THEN** the debug readout shows at least 66 fps in every 4-second window
