# Spec Delta

## Purpose
A built Arrakis world rendered in real time and aligned with the scanned room, with real objects kept visible, for use indoors while moving about.

## ADDED Requirements

### Requirement: Room-aligned world
While Dune World is active, the scanned room's floor, walls and ceiling SHALL be drawn as Arrakis surfaces (sand floor, rock walls, rock vault) at the same positions as the real ones, lit by one sun fixed in the world, and the area beyond the room SHALL be a built desert seen through window and door openings.

#### Scenario: Walking to a wall
- **WHEN** the wearer walks towards a real wall
- **THEN** the virtual rock wall is at the same distance and the wearer stops where the real wall is

#### Scenario: Window
- **WHEN** the wearer looks at a window of the room
- **THEN** the opening shows the desert beyond, fixed in the world as the head turns

### Requirement: Real things stay visible
The world SHALL be drawn only where no real surface is nearer than the virtual one by more than a margin of about 0.25 m, so furniture, people, hands, doors and objects in front of the walls are shown as the real picture, and SHALL NOT draw over anything inside that margin.

#### Scenario: Armchair against a wall
- **WHEN** an armchair stands in front of a wall
- **THEN** the armchair shows as the real picture and the wall behind it shows as rock

#### Scenario: Person walking in
- **WHEN** a person enters the room
- **THEN** they are shown as the real picture at all times

### Requirement: Safe place only
The world SHALL show only while a scanned room is loaded and the wearer's head is inside it; otherwise it SHALL fade to the plain passthrough within 0.5 s and show a notice naming the reason (no scanned room, outside the room, scene permission missing), repeated until it is resolved.

#### Scenario: Leaving the room
- **WHEN** the wearer walks out of the room
- **THEN** the world fades away within 0.5 s and the real view is shown with a notice

#### Scenario: No scanned room
- **WHEN** the filter is selected on a headset with no scanned room
- **THEN** only the plain passthrough with the Dune grade is shown and the notice says to scan the room

### Requirement: Fade while moving fast, and a way out
While the head moves faster than about 1.0 m/s the world SHALL fade down to at most 40 % opacity, returning within 1.5 s after slowing, and a controller button SHALL switch the world off and on at once without leaving the filter.

#### Scenario: Hurrying
- **WHEN** the wearer moves quickly across the room
- **THEN** the world becomes mostly transparent and the real room shows through

#### Scenario: Button
- **WHEN** the wearer presses the world toggle
- **THEN** the world disappears in one frame, and returns on the next press

### Requirement: Entering
Switching to Dune World SHALL play the Dune intro and then fade the world in over about 2 s, and switching away SHALL remove it at once.

#### Scenario: Switching in
- **WHEN** the wearer switches to Dune World
- **THEN** the intro plays and the world then fades in without a hard cut

### Requirement: Filter order
Dune World SHALL be the sixth filter, after Dune, in the same cycle, and the cycle SHALL wrap to the first.

#### Scenario: Cycle
- **WHEN** the wearer presses the switch button on Dune
- **THEN** Dune World is selected, and one more press wraps to the first filter

### Requirement: Frame rate and privacy
Dune World SHALL hold at least 66 fps in each 4 s window over 30 s on Quest 3; if not, the levers in the design SHALL be applied in order. All computation SHALL stay on the device and use only the scene data and the headset's depth on the GPU.

#### Scenario: Frame rate
- **WHEN** the wearer walks through the scanned room for 30 s
- **THEN** no 4 s window averages below 66 fps
