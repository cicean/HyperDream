## ADDED Requirements

### Requirement: Inspect individual objects in turn
The Terminator scan SHALL select one object instance at a time and bind the reveal and readout to that instance until the scan completes or the subject is lost.

#### Scenario: Neighboring objects of the same class
- **WHEN** three similar objects remain visible through a scan pass and the wearer slowly turns their head
- **THEN** each eligible instance is inspected before the first repeats; the readout never describes one while the outline highlights its neighbor.

### Requirement: Draw one visible silhouette at the appropriate scale
Large objects SHALL receive a thin white outer outline during inspection. Small objects SHALL receive one only when the boundary is reliable in both eyes; tiny objects SHALL be omitted from inspection.

#### Scenario: Mixed sizes and distracting seams
- **WHEN** the wearer looks at a refrigerator with an internal door seam, a box with a label, a mug and a pen
- **THEN** the refrigerator and box each show a single exterior silhouette when selected, not separate panels or lettering; the mug is best-effort and the tiny pen gets neither a scan nor an outline.

### Requirement: Recognize large objects without a class name
A large object that the class detector cannot name SHALL still be eligible for inspection using class-agnostic segmentation.

#### Scenario: Shipping box
- **WHEN** the wearer looks at an iHerb shipping box on a counter at about 1 m
- **THEN** it is selected for inspection and receives an exterior outline, with an unidentified-object readout if no class applies.

### Requirement: Fit outlines to combined recognition and color edges
An outline SHALL follow the object's exterior edge where the recognition boundary and a color difference in the unfiltered camera image agree, and SHALL keep the recognition boundary where color evidence is weak.

#### Scenario: Window frame inside an appliance
- **WHEN** the selected oven has a strong dark window frame inside its exterior edge
- **THEN** the outline follows the oven's outer edge, not the window frame or the cabinet beside it, and stays continuous without jagged steps.

### Requirement: Fit the same subject in both eyes
Each eye SHALL display only its own visible silhouette of the selected physical object, without requiring Room setup. A readout or brackets alone SHALL NOT count as a successful large-object scan.

#### Scenario: Parallax and occlusion
- **WHEN** the two eyes see different portions of the same box next to another box
- **THEN** the contour follows that eye's visible edge without crossing onto the neighboring box or drawing through an occluder.

#### Scenario: Near and far objects
- **WHEN** the wearer views an oven at about 2 m and a refrigerator at about 5 m
- **THEN** each eye's outline lies on the edge in that eye's own camera image, so the two eyes fuse on the object regardless of its distance.

#### Scenario: Unreliable association
- **WHEN** the images cannot be associated with the same physical object or one eye is stale
- **THEN** no stale or monocular outline is presented as a binocular match; the scan can resume when reliable paired evidence returns.

### Requirement: Headset acceptance and rollback
Acceptance SHALL use matched stationary and slow-pan Quest trials, scoring each eye separately after reveal. Within a tolerance of 2% of object width, both line fit and visible perimeter coverage SHALL reach 80% in each eye for each large test object.

#### Scenario: One eye misses
- **WHEN** either eye fails the threshold, the binocular result fails to improve both eyes against the accepted build, or the wearer reports doubled or unstable edges
- **THEN** the candidate is not retained and the accepted build is restored; neither a good phone cast nor a good single eye overrides the result.
