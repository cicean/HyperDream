## ADDED Requirements

### Requirement: World-locked 3D room mesh and plane grid in Terminator
When the Terminator filter is active and Quest 3 Room Scan (`MRUK`) data is available, the system SHALL render a world-locked 3D line grid / wireframe aligned to the scanned room geometry (`GlobalMeshAnchor` and `MRUKAnchor` planes/volumes) instead of projecting a 2D monocular camera contour (`ContourOutline`) for static surfaces and furniture.

#### Scenario: Reticle targets a scanned furniture or wall anchor
- **WHEN** the Terminator filter is active, an `MRUKRoom` is loaded, and the scan reticle ray hits a scanned `MRUKAnchor` or `GlobalMeshAnchor`
- **THEN** the system renders a world-locked 3D line grid conforming to that surface's 3D geometry and orientation with zero monocular parallax drift, and suppresses the 2D `ContourOutline` loop for that target

#### Scenario: Head rotation during active scan
- **WHEN** the user rotates their head while a scanned surface grid is displayed
- **THEN** the 3D grid remains anchored to the real-world surface across both eyes without sliding ahead of or behind system passthrough

### Requirement: EnvironmentDepth 3D grid fallback for unscanned or dynamic targets
When no `MRUKRoom` / `GlobalMeshAnchor` covers the targeted region (such as an unscanned room or a newly placed/moving object), the system SHALL fall back to a world-locked 3D surface-fitted grid driven by `EnvironmentDepth` (and/or corner-bracket framing for moving living targets) rather than reverting to a misaligned 2D silhouette loop.

#### Scenario: Room has no MRUK scan
- **WHEN** the Terminator filter is active in a room without Quest Space Setup data (or Scene permission is not granted)
- **THEN** the system falls back to `EnvironmentDepth`-fitted 3D surface grid rendering around the scan target without throwing errors or blocking Terminator HUD updates

#### Scenario: Reticle targets a dynamic or unscanned object
- **WHEN** the scan reticle targets a moving person/object not represented in the static MRUK room mesh
- **THEN** the system uses the `EnvironmentDepth` surface grid or corner brackets instead of a drifting 2D camera-mask outline

### Requirement: Preservation of Terminator scan HUD and pacing
The 3D room-mesh / depth-grid overlay SHALL preserve Terminator's existing scan lifecycle, HUD typography (`SCAN LEVEL`, `VISUAL`, `ANALYSIS`, `ASSESS`), and scan audio cues.

#### Scenario: Complete scan sequence on a 3D grid target
- **WHEN** a target is scanned from start through completion
- **THEN** the `SCAN LEVEL` counter, `VISUAL` label, `ANALYSIS` table, and `ASSESS: SUITABLE` readout appear and type in on the existing schedule alongside the 3D grid sweep
