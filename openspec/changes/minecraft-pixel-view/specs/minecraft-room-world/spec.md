## REMOVED Requirements

### Requirement: Stereo 3D with depth always on
**Reason**: The filter is rebuilt; this requirement moves to `minecraft-pixel-view`.
**Migration**: See `minecraft-pixel-view`, "Stereo 3D with depth always on".

### Requirement: Room block layer from the room scan
**Reason**: Room-scan blocks and live cubes disagreed wherever they met, and a room scan does not exist outdoors.
**Migration**: All blocks come from live depth; see `minecraft-pixel-view`, "One block world from live depth".

### Requirement: Block textures by scanned label
**Reason**: Coloured textures hid the real colours, and labels need a room scan.
**Migration**: See `minecraft-pixel-view`, "Real colour per block face" and "Neutral pixel grain".

### Requirement: Live layer for people and changes
**Reason**: There is now a single layer; people are not treated separately.
**Migration**: See `minecraft-pixel-view`, "One block world from live depth".

### Requirement: No outlines between cubes
**Reason**: Replaced by the shading requirement of the rebuilt filter.
**Migration**: See `minecraft-pixel-view`, "Shape from face shading".

### Requirement: Warm lamp light
**Reason**: Lamps were found from room-scan labels, which are no longer used.
**Migration**: None; lamp light is dropped.

### Requirement: Fallback without a room scan
**Reason**: The filter no longer uses a room scan, so there is nothing to fall back from.
**Migration**: See `minecraft-pixel-view`, "One block world from live depth".

### Requirement: Privacy
**Reason**: The filter is rebuilt; this requirement moves to `minecraft-pixel-view`.
**Migration**: See `minecraft-pixel-view`, "Privacy".
