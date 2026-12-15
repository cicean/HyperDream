# Spec Delta

## Purpose
Relighting of the real world in the Dune filter: the passthrough picture stays, but surfaces are lit by one low warm sun, with shadows, sand floors, rim light on near objects and an Arrakis sky, while keeping the wearer able to walk.

## ADDED Requirements

### Requirement: Fixed low sun
While the Dune filter is active and depth is ready, the filter SHALL light every depth surface with one sun whose direction is fixed in the world (low elevation, azimuth chosen at start), turning surfaces that face the sun gold and surfaces that face away deep brown, and SHALL NOT let any surface become darker than a floor of about 55 % of the real picture's own brightness.

#### Scenario: Turning a room
- **WHEN** the wearer looks around a room with walls facing different directions
- **THEN** walls facing the sun are lit gold, walls facing away are shaded, and the lit side does not change when the head turns

#### Scenario: Dark corner
- **WHEN** a surface faces away from the sun in an already dim room
- **THEN** it stays readable, never below the brightness floor

### Requirement: Long soft shadows
The filter SHALL darken surfaces that the sun cannot reach because depth geometry lies between them and the sun, with a soft edge, using only the headset's depth image.

#### Scenario: Chair on the floor
- **WHEN** a chair stands in sunlit floor
- **THEN** a soft shadow falls from it along the sun's direction

### Requirement: Floor as sand
Surfaces that face up and lie at floor level SHALL look like sand under the sun (a sand tint and fine ripples) and SHALL show step edges, curbs and floor changes with a bright edge line, so the path stays readable.

#### Scenario: Walking on a road
- **WHEN** the wearer looks at the ground ahead
- **THEN** the ground is sand-coloured with ripples, and a curb or step is outlined

### Requirement: Rim light on near objects
Every non-planar surface within about 4 m (people, furniture, bags, poles) SHALL get a warm rim from depth edges and grazing angles, at every walking state, so it does not blend into the scene.

#### Scenario: Person walking across
- **WHEN** a person crosses the view at 3 m
- **THEN** their outline carries a warm rim line throughout

### Requirement: Arrakis sky
Where the view direction is above the horizon, depth is invalid and the picture is bright, the picture SHALL be replaced by an Arrakis panorama (a huge low sun, dust haze, dune ridges, a rock massif) fixed in the world, keeping at least 30 % of the real picture's detail. The replacement SHALL NOT apply below the horizon, nor where depth is valid.

#### Scenario: Window to the sky
- **WHEN** the wearer looks through a window at the sky
- **THEN** the window shows the Arrakis panorama, and turning the head keeps it fixed in the world

#### Scenario: Building at distance
- **WHEN** a dark building stands in the far view
- **THEN** it keeps its real picture and is not replaced

### Requirement: Walking mode
While the head moves faster than about 0.8 m/s, the filter SHALL fade decorative layers (carving, sand streaks, sky detail) down to at most 40 % within 0.5 s and SHALL keep the relight, floor edges and rim light at full strength; decoration SHALL return within 1.5 s after the wearer slows below 0.4 m/s.

#### Scenario: Walking down a corridor
- **WHEN** the wearer walks at pace
- **THEN** the walls lose most of their carving, and the floor edge and any person's rim stay clear

### Requirement: Nothing is hidden
The filter SHALL NOT remove, cover or recolour so strongly that any object inside 4 m or any person is no longer identifiable, SHALL NOT draw anything opaque over the real picture except the sky replacement above, and SHALL keep the real passthrough as the base in every region.

#### Scenario: Obstacle in the path
- **WHEN** a pole stands 2 m ahead
- **THEN** it is visible with its rim, whatever the relight, shadow or sky settings

### Requirement: Frame rate and privacy
The filter with the relight layers SHALL hold at least 66 fps in each 4 s window over 30 s on Quest 3; if not, the levers in the design SHALL be applied in order. All computation SHALL stay on the device and use only the headset's depth and camera image on the GPU.

#### Scenario: Frame rate
- **WHEN** the wearer walks through a room for 30 s with a person in view
- **THEN** no 4 s window averages below 66 fps
