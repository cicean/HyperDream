## ADDED Requirements

### Requirement: Visible outer boundary
The decorative scan of an inanimate prop SHALL follow its visible outer boundary. For each fixture, at least 80% of the drawn line and 80% of the annotated visible perimeter SHALL lie within 2% of the object's bounding-box width of one another, measured in the same viewport after the pen reveal.

#### Scenario: Cabinet corner and curved prop
- **WHEN** a cabinet corner, a mug with a visible outer handle, and a dark prop beside a bright seam are each scanned while still
- **THEN** each fixture meets both perimeter thresholds and its labelled corner or handle extremity falls within the same tolerance; the line does not switch to the background seam.

#### Scenario: Slow pan across the same prop
- **WHEN** the headset pans slowly across each stationary fixture
- **THEN** the same thresholds apply to completed outlines on sampled frames, with motion results reported separately from still results.

### Requirement: Comparable diagnostics
The development view SHALL distinguish mask, trace, edge adjustment and displayed placement for one frozen input without saving or transmitting its pixels.

#### Scenario: Determine where the line departs
- **WHEN** the operator cycles the four overlays on a frozen prop
- **THEN** all refer to the same eye, source capture and coordinate frame, and leaving diagnostics releases the frozen input.

### Requirement: No presentation regression
The normal HUD SHALL retain its existing scan reveal and legible captions while meeting the object-edge criteria without a material frame-time regression.

#### Scenario: Matched device trials
- **WHEN** the candidate and unmodified tuning build complete three matched 30-second trials per condition at 72 Hz with diagnostics off
- **THEN** the median trial p95 CPU and GPU frame times are each no more than 5% worse than baseline; missed frames, frame age and distance from the 13.9 ms budget are reported even when the baseline already misses budget.

#### Scenario: Inspect a complete scan
- **WHEN** the scan progresses from outline reveal through its information panel
- **THEN** the line draws progressively, the active caption stays within the headset viewport, and standing text does not obscure it; phone-only clipping is recorded separately.
