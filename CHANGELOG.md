# Changelog

All notable changes to HyperDream are recorded here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [Unreleased]

### Added

- **Dune World filter** (sixth, prototype): a built Arrakis place drawn over the scanned room (walls, floor, ceiling, terrain, sky), with real things in front cut out by the headset depth, window openings showing the desert, safety fade outside the room or when moving fast, thumbstick toggle, and a brutalist sandstone skin on scanned furniture. Needs a scanned room and the scene permission. Keys in tune.json: `world`, `worldMargin`, `worldFog`, `worldRock`, `worldRes`, `sunElev`, `sunYaw`. Reads as artificial; see openspec change `dune-world-room`.
- Live camera filter app for Meta Quest 3: stereo passthrough camera frames (one camera per eye) drawn over the real
  surroundings, with the system passthrough layer around them given the same look, so the whole view is filtered.
- **HUD filter** (default): black and white with moderate contrast, a red frame near the edge of the view, a top-left status
  block, a right data panel and a bottom-left status bar on translucent dark panels.
- **Person detection**: YOLO11n re-cut to a 320 by 320 input runs on the headset a few times per second, drawing a red target
  box with `TARGET 001 / PERSON 89%`, a short lock-on animation, room-anchored boxes with smoothing, and stable ids per person.
- **Minecraft filter** (replaces Pixel art): the real room rebuilt as 3D cubes from the headset depth (Meta Depth API). Each pixel is placed in the room, snapped to a world-fixed 6 cm cube and drawn as the true cube face seen from where you stand (perspective and parallax), 8x8 texels per face sampled from the camera so objects stay recognisable, Minecraft face shading (top 1.0, front 0.8, sides 0.6), block textures, stepped light, bright areas as pale glass. Needs the scene permission (USE_SCENE).
- **Cuphead filter** (4th, after Minecraft): the whole view redrawn as a 1930s hand-drawn cartoon: flat cel fills in a faded vintage palette, black hand-inked outlines of varying width, room-fixed paper/gouache texture, old-film grain, dust, scratches, flicker and vignette, and a 12 Hz "boil" that re-draws lines and texture. Procedural shader only; no new permission. Reference: Cuphead footage. Sound is a follow-up.
- **Dune filter** (5th, after Cuphead): the real world as Arrakis, in layers. First layer: a warm ochre grade over the whole view (near black-brown shadows, ochre mid tones, cream-gold highlights, low contrast), carried by the system passthrough so there is no frame. On top, an overlay draws: haze, vignette and grain; carved sietch surfaces (coffered ceilings and glyph wall panels as relief, shaded against a fixed light, lamp pools from picture brightness; tune keys `panelSize`, `relief`, `carveGain`, `lampGain`, `haze`, `grain`, `vignette`); wind sand only outside the depth range and outside windows, fine dust motes indoors (`sandDensity`, `windSpeed`, `windYaw`, `dustDensity`); and a desert costume on people: hood, a gold line along the silhouette, and a swaying chain veil on a person the pose model found a face on (`costume`, `trim`, `veilSway`). The faint linen texture is not drawn yet. Needs the scene permission for depth; without it only the grade, haze and grain show, with a notice. On entering there is a short intro (about 4 s, once per switch, skipped by switching on; tune key `intro` = 0 turns it off): a procedural sandworm bursting out of the dunes in cream haze, then a dark teal title card with an orange flare and the text `DUNE FILTER` / `FOR QUEST 3` (own typography, no film logo, no date). Sound (`SoundProfile.Dune`): the intro plays a clip cut from the reference trailer when `Assets/Audio/DuneIntro.wav` exists on the build machine (extracted locally, git-ignored, like `MatrixMusic.wav`), else a synthesised rumble and swell; the music is an original synthesised drone with a slow chant-like pad, looping. Relight (change `dune-world-relight`): the real picture stays and a fixed low warm sun lights what the depth sees (gold on the sun side, brown on the other, never below about 55 % of the real brightness), with soft shadows marched through the depth image, the floor as sand with ripples and outlined steps and curbs, a warm rim on near non-flat objects, and an Arrakis sky only above the horizon where depth is missing and the picture is bright. While walking (head faster than 0.8 m/s) carving and sand fade and the safety layers (relight, floor edges, rim) stay. New tune keys: `sunElev`, `sunYaw`, `sunGain`, `shadeFloor`, `shadow`, `sandFloor`, `rim`, `sky`, `walk`, `intro`, `introCover`, `introDepth`. Change: `openspec/changes/dune-arrakis-filter`.
- Controls: right controller A (next filter), B (raw view on and off), left controller X (debug readout).
- Debug readout and log lines: frame rate against the display target with a low-frame-rate flag, camera frame age, camera state,
  detector state and run time (`[HyperDream] perf: ...`, `[HyperDream] detect: ...`).
- Camera permission flow: request at first launch, no frame read before it is granted, and a fallback that keeps the system
  passthrough (still filtered) with a short notice if it is refused.
- Project setup and build tooling: Android/IL2CPP/ARM64 settings, scene builder, app icon, development APK build, all from
  the command line (`HyperDream.EditorTools.HyperDreamSceneBuilder`).
- Unit tests for filter selection and detection tracking (10 tests).
- Documentation: `README.md`, `docs/camera-access.md`, `docs/test-notes.md` and the OpenSpec change
  `hyperdream-quest3-passthrough-filter-mvp` (proposal, specs, design, tasks).

### Changed

- The camera picture fades into the system passthrough at its border, so there is no visible window edge.
- Each camera frame stays fixed in the room at the head pose it was taken at, so the picture does not swim when turning.
- The person model runs a few layers per frame instead of all at once, keeping the frame rate at 68 to 72 fps
  (it dropped to 43 to 45 fps when run in one go at 640 by 640).
- Detections are matched between updates in room angles instead of image coordinates, so one person no longer gets two
  boxes while the head turns.

### Security and privacy

- Camera frames are processed on the device only: no file, screenshot, or network calls in the frame path.
- The built app has no `android.permission.INTERNET` (the build removes Unity's default one).

### Known issues

- Boxes trail a person who moves fast (one detection takes 150 to 250 ms).
- A faint seam can remain where the camera picture meets the system passthrough, because the picture is drawn at 1 m.
- The "camera permission denied" notice text is too large.
- The person model is GPL-3.0 / AGPL-3.0 licensed: fine for development, not cleared for a store release.
- Not yet measured: street scene frame rate and latency; on-device session with a second headset owner.
