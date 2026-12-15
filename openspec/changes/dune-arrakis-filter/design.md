# Design

## Context

See proposal.md for motivation and the exploration decisions. State of the code this builds on (read, not changed unless stated):

- Matrix already has the pattern needed here: the system passthrough carries a colour ramp as the base layer, and an inside-out sphere overlay (`MatrixRain` / `FloretMatrixRain`) reads Meta environment depth to lay a world-fixed, metric pattern on real surfaces (`openspec/changes/matrix-surface-rain/design.md`: surface point from depth, normals from taps, planarity weight, 4.5 m range, hysteresis on tangents, floating specks, depth lifecycle with a notice).
- `RedRamp`, `GreenRamp`, `CupheadRamp` (pure, `Floret.Core`) plus `FloretRamp.cginc` colour the passthrough layer and the feed shader from one table; `FilterDefinition` has `useRamp`, `rampKind`, `systemPassthroughOnly`, `autoExposure`, `detectPeople`, `showTargetBoxes`.
- `PersonDetector` runs a segmentation model about 3 times a second (80 or 104 px mask, 300 to 700 ms old on screen), keeps a box-relative face anchor (`HasFace`, `Face`) from a pose model that currently runs only during living-thing scans, and `ContourTracer`/`ContourFilter` give a smoothed, spring-damped contour.
- `FilterController.filters` is an array built by the scene builder; `FilterSelection` wraps by count.
- Lesson recorded in matrix-surface-rain task 3.4c: person silhouettes drawn as a filled luminous figure were tried on device and dropped because the lagging mask read as a moving shape.

## Goals / Non-Goals

**Goals:**
- One filter whose base look is complete without depth or detection (the grade), with the sietch surfaces, sand and costume as layers that can fail separately.
- Carved relief that reads as stone, not as an effect: shaded, lit by pools, not self-luminous.
- A person costume that tolerates 300 to 700 ms of detection lag.

**Non-Goals:**
- Sharing code with Matrix by refactoring it (Matrix is another owner's file set; a shared include is a follow-up).
- Any new model or downloaded asset; any sound (follow-up, `SoundProfile.None` for now).
- Matching film frames; the grade and layout are tuned on device from screen captures.

## Decisions

**1. Two layers, like Matrix.** Base: system passthrough with the Arrakis ramp (`RampKind.Arrakis`, `systemPassthroughOnly`, auto exposure), so the whole field of view is graded with no frame. Overlay: an inside-out sphere under the centre eye (`FloretDuneSietch` shader, premultiplied alpha) that draws haze, carved relief, sand, dust, vignette and grain over it. The overlay shows relief by two layers of colour at once, a dark brown with alpha for the recess and shadow side and a cream with alpha for the lit lip, not by adding light, so it never washes out.
- Rejected: drawing the whole picture in the overlay shader (Cuphead style). It would lose the periphery match and cost a second full-field camera read for something a colour ramp does.

**2. Ramp.** `DuneRamp` (pure, `Floret.Core`) and `FloretDuneRamp()` in `FloretRamp.cginc` (added function, existing ones untouched, "keep in sync" comment as for the red ramp). Stops: near black-brown 0, deep brown 0.25, ochre 0.55, cream-gold 0.8, pale cream 1. Starting values are estimates from the two reference images; final values come from device captures (as the red ramp's measured gamma note shows). Lifted blacks and a trace of real hue (`hueKeep`, default 0.12) are applied in the feed shader only; the periphery uses the ramp alone.

**3. Depth plumbing: copy, do not share.** `DuneSietch` (component) owns the `EnvironmentDepthManager` while Dune is active exactly as `MatrixRain` does: enable on start, request the scene permission if missing, disable on disable/destroy, `_DepthOn` flag, a repeated toast with the reason while not ready. Device limits come from `MatrixDeviceProfile` (read only). The shader gets its own copy of the surface-point, normal and planarity helpers in `FloretDepthSurface.cginc`; Matrix keeps its own. Merging the two copies is a follow-up once both are stable.

**4. Carved panels (surfaces).** From the surface point `P` and normal class (ceiling, wall, floor):
- Ceiling: world-fixed coffer grid, cell 0.7 m (`panelSize`), each coffer a recessed rectangle with a stepped rim.
- Wall: panel rows of 0.45 by 0.7 m, with a lintel band every 2.4 m.
- Floor: left plain (only grade, lamp pools and dust), so the room does not look wallpapered.
- Inside each panel, 3 to 5 rows of glyph cells (4 cm); each cell draws one or two wedge strokes chosen by a hash (a small analytic family of wedges and bars, no atlas texture, no font).
- Relief: a height field from the panel and glyph distance functions; its gradient tilts the depth normal and the shade is `dot(n', L)` against one fixed world light direction `L` (up, to one side, slightly forward), giving one lit lip and one shaded side for every edge. Strength `relief`.
- The same weak-surface rule as Matrix (planarity, area coherence, grazing fade, range fade to 4.5 m) multiplies the carving weight, so clutter keeps the plain graded picture.
- World-fixed: every coordinate comes from `P` in world space, panels snap to the room grid, so walking along a wall carries the panels past at walking pace. Tangent azimuth is snapped in 15 degree steps with hysteresis, as in Matrix, so noisy normals do not make panel edges shimmer.

**5. Lamp pools.** Surface brightness gain = blurred luminance of the real picture at the surface's projection (inside the camera view; flat 0.5 elsewhere), raised to a power (`lampGain`, default 2.2) so falloff is hard, times a faint slow flicker (about 0.4 Hz, amplitude 6 %). The real lamps in the room therefore light the carvings; no light positions are invented.

**6. Wind sand outside, dust inside.** The gate is the depth state per pixel: invalid or beyond 4.5 m is "outside" (windows, doors, far distance), anything else "inside".
- Outside: three virtual shells (about 6, 18 and 60 m). On each shell the view ray gives (azimuth, elevation); cells are hashed in that space and advected along a world-fixed wind azimuth (chosen at start from the headset's initial yaw, so it is stable for the session). A grain is drawn as a streak stretched along the wind, length from `windSpeed` and shell distance (near shell: long, bright, fast; far shell: fine, faint). A slowly drifting low-frequency noise gives the haze curtain (`haze`). Cost: 3 hash taps and one noise tap per pixel.
- Inside: world-fixed 3D hash grid (0.4 m cells, at most one mote per cell), drifting slowly down and sideways, drawn as soft small discs marched up to the surface depth along the pixel ray (the Matrix floating-specks idea). Density `dustDensity`, default sparse.
- Gate stability: the outside weight is smoothed in space (a wide tap ring so a single invalid texel does not open a hole; the same hole-fill as Matrix's surface point) and gated by the brightness of the real picture (a dark glossy thing is not a window). A per-pixel smoothing in time was planned but dropped: the shader has no per-pixel history and depth cannot be read back to the CPU cheaply, so there is no honest place to hold it. If device tests show flicker at gate edges, the lever is a wider ring, not a time filter.
- Rejected: sand drifting through the whole room. It would cover the carvings and contradicts the sealed-sietch look (decision taken in exploration).

**7. Costume.** One component `DuneCostume` listens to a read-only snapshot of the person detector. Boxes come from the existing `PersonDetector.CopyTargets`. The only change to existing code is a small additive accessor on `PersonDetector` for what is private today (contour points, mask, `HasFace` and the face anchor of each person); no behaviour change for Terminator or Matrix. Elements, ordered by tolerance to lag:
- **Veil**: five bead chains from ear to ear below the eyes and three strands to the chest, anchored to the face keypoints carried in box-relative coordinates (so they move with the box between detections), simulated as damped springs (chain segments, response about 0.15 s), drawn with the existing `LineMesh` strip plus small bead quads. Sway hides the lag.
- **Hood**: a procedural cloth shape (rounded arch above and beside the head, a fold line, a draped drop to the shoulders) on a quad placed in the person's plane at the head box, using the same placement as the head analysis. Cream-gold fill, a darker lining, no photographic content.
- **Gold trim**: the person's traced contour (from `ContourFilter`, already spring-damped and dead-zoned against jitter) drawn as a gold `LineMesh` strip with a diamond motif at regular spacing along it, plus the hood edge. Dashing and overlap handling reused from the existing contour rules.
- **Linen texture**: a quad over the box that samples the mask with a wide soft edge and draws a woven pattern and fold shading, strength `linen`, default 0.2. Because of the earlier lesson (matrix-surface-rain 3.4c) this layer is explicitly droppable: set to 0 and everything else is unchanged, and the task list ends with a keep/drop decision from device footage.
- Face-less people (back turned): trim and linen only, no hood or veil. Hood anchor falls back to the top of the mask.
- Head anchor: the hood and the head position come from the person's box with `FaceRegion.FromPersonBox` (the head at the top of the box), the same estimate Matrix uses for its face ellipse, through the existing `PersonDetector.CopyTargets` (world-space box corners per person); no pose run is needed for that. The veil needs to know that a face is turned towards the wearer: that comes from the pose model (`HasFace`, box-relative nose and face width), run on the person's crop at most once per second per person (it currently runs only during scans, about +80 ms per run), and the veil is hidden until a face has been found. Where the pose anchor exists it refines the head position; otherwise the box estimate is used.
- Rejected for this change: flared sleeves and hem outside the mask (the earlier mock). They would trail visibly behind a walking person and need body keypoints beyond nose and eyes. Follow-up if the first costume holds.

**8. Entering.** `_Reveal` 0 to 1 over 2.5 s: the haze and sand curtain thicken first, the carved panels fade in from the nearest surfaces outwards (by `z`), the costume last (1.0 s later). It reuses the Matrix reveal clock pattern.

**9. Filter definition and wiring.** `Assets/Filters/Dune.asset`: `useRamp` with `RampKind.Arrakis`, `systemPassthroughOnly`, `autoExposure` (target tuned on device), `detectPeople` true, `showTargetBoxes` false (the costume uses the detections itself), `soundProfile` Dune, overlay prefab with `DuneSietch` and `DuneCostume`. Scene builder grows `filters` to five. `FilterSelection` already wraps by count; a five-filter cycle test is added.

**9b. Intro and sound.** With the supplied clip (`Assets/Video/DuneIntro.mp4`, 1280x720, 10 s, H.264; wired by the scene builder as `DuneIntro.clip`), `DuneIntro` plays it with a `VideoPlayer` into a render texture, mapped by view direction onto a head-locked inside-out sphere so it fills the whole field (the whole 16:9 picture is kept inside the view, `introCover` 0.85, because its title spans 62 % of the width and cropping pushed it out of the lens; what lies beyond the picture is filled by its own edge, blurred and fading, never black strips; tune key `introCover`), fading in 0.4 s and out 0.6 s (decided on the headset: a floating screen was rejected). The edges are extended and softly vignetted; the generator's sparkle mark is painted over with the picture beside it; a pseudo 3D shift per eye from a guessed depth (lower and brighter parts nearer, tune key `introDepth`, 0 = flat) gives the picture relief without a depth model; the video is silent and its soundtrack is `Assets/Audio/DuneIntro.wav` played by `FilterAudio` as the entry sound (the music starts at 80 % of it, at about 8 s). `DuneSietch` and `DuneCostume` wait for the intro (video length plus 0.3 s). The procedural version below is the fallback when no clip is assigned. Procedural: `DuneIntro` (a component on the overlay prefab) runs a timeline of about 4 s on a small inside-out sphere or quad shell in front of the eyes, using the `Floret/DuneIntro` shader (premultiplied alpha, drawn over the passthrough): 0 to 2 s a worm mouth built from rings of teeth (radial noise, a dark throat, a dust cloud advancing and fading to cream haze, a low sun-bleached sky); 2 to 4 s a dark teal gradient with an orange horizontal flare, and the text as a `TextMesh` with a thin font, wide letter spacing, fading in and out. The text is configurable on the component (default `DUNE FILTER` and `FOR QUEST 3`). `DuneSietch` waits for the intro to finish before its reveal starts (`_Reveal` begins at the end). The switch button during the intro calls `Skip()`. The intro sound is `Assets/Audio/DuneIntro.wav` (the video's soundtrack, extracted with a browser decode); if absent, `SoundSynth.DuneEntry` (a low rumble with a rising swell and a single sub hit) is played. Ambient: `SoundSynth.DuneMusic`, a low drone plus a formant-filtered, slowly gliding vocal pad in a minor mode, loop-safe, rendered on a worker thread like the Matrix and Cuphead music; `SoundProfile.Dune`. Assumption: the chant of the film could only be measured (loudness and zero crossings), not listened to, so the pad needs tuning by ear on the headset. Key `intro` (0 disables).

**10. Tuning.** New `tune.json` keys: `panelSize`, `relief`, `lampGain`, `windSpeed`, `windYaw`, `sandDensity`, `dustDensity`, `haze`, `grain`, `vignette`, `hueKeep`, `linen`, `veilSway`, `trim`. Tuned on device from screen captures, then baked into the scene builder values.

## Risks / Trade-offs

- [Depth is wrong on glass, dark glossy things and very far surfaces, so "outside" may open indoors] → space and time smoothing of the gate, a brightness hint (outside weight needs the real picture to be at least a little bright), a `sandDensity` that can be turned to 0, a first device test with a window, a black TV, a mirror and a glass table.
- [Ceilings and plain walls have weak texture and the depth may be noisy] → same weak-surface rule as Matrix (fade to the graded picture), wider tap ring and larger angle step if normals are noisy.
- [Person mask lag makes the linen layer read as a moving shape (already seen once)] → linen is faint and switchable, hood/veil/trim do not depend on it, drop it if the device footage says so.
- [Pose run for the veil costs frame time and is not continuous] → crop-based, at most 1 Hz per person, anchor carried in box coordinates, veil is hidden when no face has ever been found rather than guessed.
- [Frame rate: depth taps, panel and glyph distance functions, sand shells and dust march in one pass, plus costume geometry] → measure first; levers are half-resolution normals, dropping glyph rows beyond 3 m, dust march steps 2 instead of 3, and skipping the far sand shell.
- [Two copies of the depth-surface code (Matrix and Dune)] → accepted for now to avoid touching Matrix; list a consolidation follow-up.
- [The grade values are estimates from two stills] → treated as starting values and tuned on device; `hueKeep` and the ramp stops are tune keys.

## Open Questions

- Which wind direction reads best relative to the wearer's start orientation (side-on gives the clearest streaks). Answerable on device, no effect on specs.
- Whether the glyph script should stay purely invented or take a few stroke shapes from the reference stills. Answerable while tuning the shader, no effect on specs.
