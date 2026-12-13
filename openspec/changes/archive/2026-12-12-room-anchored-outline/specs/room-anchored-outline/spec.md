## ADDED Requirements

### Requirement: Size-tiered outline policy
The scan SHALL classify each detected object as large, medium/small or tiny by its estimated physical size. Large objects SHALL always be outlined; medium/small objects SHALL be outlined only when their fit is trustworthy; tiny objects SHALL NOT be outlined.

#### Scenario: Mixed scene
- **WHEN** a refrigerator, a mug and a pen are in view
- **THEN** the refrigerator is outlined, the mug is outlined only if it passes the fit check, and the pen has no outline.

### Requirement: Room-scan distance for large objects
For large objects the outline SHALL be placed at a distance derived from the user's existing Room scan, read without modifying it, so that the outline follows the visible edge in each eye separately.

#### Scenario: Large object in the left and right eye
- **WHEN** a refrigerator or large box that exists in the Room scan is outlined
- **THEN** in the headset the line lies on that object's visible edge in the left eye and in the right eye, without a doubled or offset line in either eye, and stays steady for 5 seconds.

#### Scenario: Room scan missing or outdated
- **WHEN** no Room scan exists or the object is absent from it
- **THEN** the app SHALL report this to the user and ask for a scan update rather than rescanning silently or guessing a distance.

### Requirement: One simple contour per object
Each object SHALL have a single merged outer contour. Internal details and fragments below the minimum size SHALL NOT be drawn separately.

#### Scenario: Object with handle and label
- **WHEN** a box with a label, or a mug with a handle, is scanned
- **THEN** one outer outline is drawn and the label or inner details are not outlined separately.

### Requirement: Per-eye acceptance and rollback
Edge fit SHALL be judged in the headset for each eye separately; a phone cast SHALL be auxiliary only. A candidate that does not improve both eyes SHALL be rolled back.

#### Scenario: One eye improves only
- **WHEN** a trial improves the fit in one eye and not the other
- **THEN** the change is reverted, the previously accepted build is restored, and the result is recorded.

### Requirement: Temporary spatial permission
The spatial-data permission SHALL be enabled only for the trial and revoked afterwards.

#### Scenario: Trial ends
- **WHEN** a trial finishes or is rolled back
- **THEN** the permission is verified denied and no temporary tuning files remain.
