# Proposal

## Why

The product plan gets a fifth look: the real world as Denis Villeneuve's Arrakis (Dune, Dune: Part Two, with Blade Runner 2049 as the same family of restrained, monumental imagery). Unlike the earlier filters (red HUD, green code, blocks, cartoon), this one is not an effect laid over the picture but a place: a warm, hazy, almost monochrome desert world, a carved-stone Fremen sietch indoors, wind-blown sand outside, and people dressed as desert dwellers in "retro-futurist" (ancient craft, science-fiction purpose) costume.

Sources of the look (read from cinematography interviews and two user-supplied reference images, not from the film frames themselves):

- **Arrakis grade**: close to neutral, desaturated-leaning browns, ochres and greys, white-hot skies, deep chocolate shadows; orange appears as an accent, not as an overall wash. Not a flat beige: the highlights are cream-gold and the shadows are near black-brown.
- **Sietch interior** (reference image 2): rough sandstone with a coffered ceiling, every coffer carved with rows of glyph panels; one or two low warm lamps with a hard falloff; black cloaks against pale linen.
- **Costume** (reference image 1, "future retro-ism"): gold embroidery, chain veils across the lower face, hoods and wraps, all in one ochre-gold family.
- **Wind and sand**: sand is a property of the outside world; the sietch is a sealed, quiet space.

Decisions taken in exploration (2026-12-10): only the Arrakis look is built (Giedi Prime infrared black and white and the Blade Runner orange fog are not part of this change); sand flows only outside the depth range and outside windows, indoors there is only fine dust; people get a first-version costume of hood, chain veil, gold contour trim and a faint fabric texture, without flared sleeves or hem.

## What Changes

- **New filter "Dune"**, fifth in the list (HUD, Matrix, Minecraft, Cuphead, Dune), same switch button.
- **Arrakis grade** over the whole field of view: a luminance-to-colour ramp (near black-brown, ochre, cream-gold) with a little of the real hue kept, lifted blacks, a soft warm haze that grows with distance, dark vignette and fine grain; the system passthrough layer carries the matching ramp so there is no visible frame.
- **Sietch surfaces**: from the headset's environment depth, ceilings become coffered grids and walls become carved panels of an invented wedge-like script, lit as relief (normal-based shading with a fixed light direction, a bright lip on one edge, dark in the carved line), with warm lamp-like pools that fall off hard. Carved, not glowing: the layer darkens and shades, it does not add light the way the Matrix code does.
- **Wind sand**: outside the depth range (windows, doors, outdoors, far distance) a world-fixed wind carries stretched grains and a drifting haze curtain; near and indoors only a sparse set of fine dust motes in the air.
- **Costume on people**: on detected people, a hood above the head, a hanging chain veil across the lower face (anchored to the pose keypoints, with spring sway), gold trim along the traced contour and a faint linen texture inside the mask.
- **Entering intro** (once per entry, skippable): the 10 s intro video the user generated (`Assets/Video/DuneIntro.mp4`: a worm bursting out of the dunes, then the title card `DUNE FILTER` / `FOR QUEST 3`, no date, no studio marks) plays over the whole field of view (head locked, edges cropped to fill it), and its audio (`Assets/Audio/DuneIntro.wav`, the same clip's soundtrack) plays as the entry sound, then the music starts and the look is revealed. If the video is missing, a procedural intro of about 4 s plays instead: a sandworm mouth bursts out of the dunes toward the camera in a cream haze (about 2 s, modelled on seconds 6 to 8 of the user's reference trailer), cuts to a dark teal title card with an orange lens flare and thin wide-tracked text (about 2 s, modelled on seconds 8 to 10): wordmark `DUNE FILTER`, subline `FOR QUEST 3`, no date, no studio marks, original typography (not the film's logo). Then the haze and sand wash in over about 2.5 s.
- **Sound** (`SoundProfile.Dune`): the intro plays the soundtrack of the intro video, with a synthesised rumble as fallback when the file is absent; the ambient music is an original synthesised low drone with a chant-like vocal pad (`SoundSynth.DuneMusic`).
- Everything visual is procedural: no texture, model, video or film footage is added. No film footage or score is in the repository: the video and its audio are the user's own generated clip.
- Out of scope: the film's footage, logo and score; Giedi Prime and Blade Runner looks, flared sleeves and hem outside the person mask, a new face-landmark model, replacing real clothing geometry, indoor sandstorm, eye-tracking.

## Capabilities

### New Capabilities
- `dune-filter`: Arrakis grade, sietch carved surfaces, outdoor wind sand and indoor dust, person costume, entering effect, switching, frame rate and privacy.

### Modified Capabilities
<!-- None. The filter list grows by one entry; the existing switching requirement is unchanged. -->

## Impact

- Code: new shader(s) for the Dune pass (grade ramp, sietch surfaces, sand) and for the costume overlay; new `DuneRamp` pure helper in `Floret.Core` (shared by C# and shader checks, like `RedRamp`/`GreenRamp`/`CupheadRamp`); new component(s) for the overlay (camera image, depth, tune.json keys, reveal) and the costume (anchors from `PersonDetector`); `RampKind` gains `Arrakis`; scene builder entries and `Assets/Filters/Dune.asset`; fifth slot in `FilterController.filters`; tests for the pure helpers and the five-filter cycle.
- Reuses, read-only: the Meta environment-depth set-up used by the Matrix surface look (`EnvironmentDepthManager`, `USE_SCENE`), `PersonDetector` masks, pose keypoints and contours, `ContourTracer`, `LiveTuning`, `FilterDefinition` periphery and ramp settings. Matrix and Terminator code is not edited.
- Docs: README, CHANGELOG.
- Performance: depth normals (about 9 taps) plus carved panels plus a particle march in one full-view pass; must hold 66 fps like the Matrix surface pass.
- Privacy: unchanged. The camera image and depth only reach the GPU; nothing is stored or sent. The scene permission is the one the Matrix surface look already asks for.
