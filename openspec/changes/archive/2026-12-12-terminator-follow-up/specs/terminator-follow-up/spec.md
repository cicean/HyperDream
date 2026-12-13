## ADDED Requirements

### Requirement: Object outline fidelity and stability
The decorative outline of a household object SHALL meet the edge-fit criteria in the active `improve-object-outline-fidelity` change. A stationary target's outline SHALL move no more than 0.3% of its box size between consecutive frames during a five-second still-target check; the moving outline SHALL follow the target while changes in shape are filtered.

#### Scenario: Noise and motion
- **WHEN** a stationary object is observed for five seconds and then the headset pans slowly
- **THEN** the still-frame stability limit is checked separately from motion lag and the edge-fit results.

### Requirement: Occluded and visible edges
The outline SHALL be solid on visible edges and dashed only where a nearer target's silhouette hides it.

#### Scenario: Overlapping targets
- **WHEN** two household props overlap
- **THEN** visible portions remain solid and hidden portions are dashed; overlapping boxes alone do not make a line dashed.

### Requirement: Sequential scans
Objects, people and animals SHALL be scanned one at a time from the screen centre outward; the pen SHALL trace the object contour from the top clockwise and the sequence SHALL reveal, hold and fade.

#### Scenario: Targets and head movement
- **WHEN** multiple targets are in view and the wearer turns their head
- **THEN** the next unscanned target nearest the current screen centre is selected, with no simultaneous scans.

### Requirement: HUD presentation and search
The Terminator view SHALL maintain a uniform red full field, legible HUD pages and non-overlapping scan text. Search mode SHALL show its animated grid, lines, reticle and captions and hand over to the next scan.

#### Scenario: Exposure and page transition
- **WHEN** the wearer turns their head, changes room lighting and starts a scan
- **THEN** no feed-edge colour step or dark rectangle appears, exposure recovers in about two seconds, and standing pages fade within 0.3 seconds to avoid overprinting scan text.

#### Scenario: Idle search
- **WHEN** search mode is entered after one second without a scan
- **THEN** the grid grows in about 0.3 seconds, its scan lines change at least eight times per second, the reticle hops and the acquire hand-over occurs within 0.3 seconds.

### Requirement: Film colour comparison
The feed and HUD SHALL be checked against the historical film palette: feed mid-tones within 12 per channel of (130, 37, 35) with hue -2 to +10 degrees; main text within 15 per channel of (168, 198, 193); outlines within 15 of (240, 232, 228); mesh and grids on black within 15 of (160, 185, 191).

#### Scenario: Matched cast
- **WHEN** a representative phone cast is measured by pixel bucketing under controlled lighting
- **THEN** the feed and applicable HUD elements are reported separately against their stated limits.

### Requirement: Sound and performance
Typing clicks SHALL be audible and comfortable, limited to 30 per second and mutable. Performance SHALL be assessed separately from contour fit and SHALL retain the existing device and person-latency acceptance targets.

#### Scenario: Device timing
- **WHEN** the filter runs with a person in view for 30 seconds
- **THEN** the debug readout is at least 66 fps and detection updates are at most 300 ms; the historical target is about 250 ms, with pose adding at most 80 ms.

#### Scenario: Walking target
- **WHEN** a person walks at 1 m/s
- **THEN** their outline trails by less than half their width.

### Requirement: Deferred living-subject presentations
The near-body and far-head presentations SHALL retain their historical acceptance requirements and be separately verified after object-edge work. Face landmarks and any model choice SHALL require separate approval.

#### Scenario: Body and head review
- **WHEN** near-body and far-head device checks are performed
- **THEN** the body sweep and grid placement and the fixed, uninterrupted head-analysis sequence are compared against their respective reference frames.

#### Scenario: Face analysis follow-up
- **WHEN** the deferred face analysis is developed
- **THEN** its fitted mesh or approved fallback, enhancement, readouts and consistent fictional profile sequence are checked against the archived fidelity requirements.

### Requirement: Complete comparison
The full Terminator sequence SHALL be evaluated against the reference film independently of shorter outline checks.

#### Scenario: Final review
- **WHEN** the filter is ready for overall acceptance
- **THEN** a new 60-second cast is used to rescore the gap table, missing scenes are recorded separately, and the original film rubric is scored with a target of at least 70 out of 100.
