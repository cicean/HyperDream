## Context

HyperDream is a Quest 3 passthrough-filter app (Unity 6, OpenXR, Meta XR SDK). The first Minecraft filter (PR #12) drew room-scan boxes, then live depth cubes on top; a block memory was being added as a third layer. Headset captures showed that every visible fault sat on a border between two layers. Two tests from that work shape this design:

- Tinting a coloured tile (red-brown planks) with the camera colour left the tile's own colour on top. Only a luminance pattern times the real colour gave real-looking colour.
- Sampling the camera per texel (8x8 per face) looked like a photo pasted on blocks. One colour per face looked like blocks.

The filter is meant to be worn while walking outside, so it cannot depend on a room scan.

## Goals / Non-Goals

**Goals:**
- One source of geometry and one colour rule, so no two layers can disagree.
- Blocks that follow real objects and keep their real colours.
- Works with no room scan, indoors and on the street.
- Frame rate no lower than the first filter without memory (43-63 fps measured), aiming at 72.

**Non-Goals:**
- Block memory or anything stored between frames.
- Room scan, furniture labels, lamp light.
- Special handling of people (they become blocks like anything else).
- Choosing a texture by hue, or adding new texture packs. Compared later, after the single-grain look is accepted.

## Decisions

**1. Geometry comes from live depth only.**
One full-view pass per eye. For each pixel, the eye ray is followed through a world-fixed grid of cubes near the depth surface, and the first cube that the depth surface occupies is drawn with its true faces. Cubes are fixed to the world, not the head, so they stay put under head movement.
*Alternatives:* room scan only (clean, but furniture is plain boxes and it fails outdoors); one voxel grid fed by depth (stable, but it is what the abandoned memory work was, and the most complex).

**2. One cube size, tunable.**
Default 12.5 cm, live key `voxel`. A size that grows with distance is left as an open question, to be decided from captures.

**3. Colour: one real colour per block face.**
Camera sampled at the face centre from a blurred level of the picture (area average), reduced to `posterize` steps per channel (default 8), multiplied by the grain (decision 4) and face shade (top brightest, bottom darkest). Where a face centre falls outside the camera picture, the sample is clamped to the nearest picture edge, so there is no second colour rule and no hole.
*Alternative:* palette colour picked by hue (first filter) - rejected, it replaced real colour.

**4. One neutral grain.**
A 16x16 luminance-only pattern with mean 1, point-filtered, strength `grain`. Made from the existing CC0 atlas or drawn new and released CC0. No coloured tiles in this version.

**5. Far view: cells fixed in world direction.**
Past `far` metres, or where depth is missing, the view is divided into cells by world direction on a shell around the wearer. Each cell uses the colour rule of decision 3. Cells do not turn with the head. Their angular size matches a near cube seen at `far`.
*Alternatives:* a screen-locked grid (swims when the head turns); leaving far view as raw passthrough (two looks in one picture).

**6. Depth noise handled before snapping.**
Depth is taken as the median of a small neighbourhood, and the surface point is pushed a fraction of a cube along the ray before it is snapped to the grid, so that noise on a flat wall does not move it between two cube layers.

**7. Remove, then rebuild.**
All first-filter Minecraft code is deleted first, in its own commit-sized step, with the build and EditMode tests green, before the new pass is written. The filter entry, sounds and CC0 atlas stay.

**8. Indoors first.**
The first build is judged indoors from headset recordings. The street check is a separate task group that starts only after the wearer accepts the indoor look.

## Risks / Trade-offs

- [Block edges flicker, as nothing is remembered between frames] → decision 6; measured on the headset. If still too strong, a later change may add smoothing; not solved here.
- [Visible seam where near cubes hand over to far cells] → same colour rule on both sides; `far` tunable; checked in captures.
- [Clamped colour smears at the edge of the camera picture] → accepted for this version; reported if it shows.
- [Depth reach outdoors, in sunlight, is unknown] → street check task group measures it before anything is tuned for it.
- [Removing room blocks loses the tidy straight walls of the first filter] → accepted; the wearer chose blocks that follow real objects.

## Migration Plan

Work on branch `feature/minecraft-v2` from master. The abandoned memory work is kept only as a patch file outside the repository. Roll back by not merging the branch.

## Open Questions

- Should cube size grow with distance?
- Should cubes and far cells have a light edge shade so the grid reads, or stay with face shading only (the first filter had no outlines)? Offered as a live key and decided from captures.
