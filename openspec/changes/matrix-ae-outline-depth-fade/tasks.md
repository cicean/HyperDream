## 1. Outline and base

- [ ] 1.1 Enable edge rendering in `Assets/Filters/Matrix.asset` with a bright green edge colour
- [ ] 1.2 Soften the dark cut of the Matrix colour map / `baseDim` so dark areas keep faint tone

## 2. Shader

- [ ] 2.1 Add a wide, weaker contour sample to `HyperDreamMatrixRain.shader` as glow (`lineGlow` strength)
- [ ] 2.2 Fade rain and base dimming at depth edges (`edgeFade`)
- [ ] 2.3 Fade rain, base dimming and depth lines near the depth field-of-view border (`depthBorder`)

## 3. Tuning keys

- [ ] 3.1 Register `lineGlow`, `edgeFade`, `depthBorder` in `MatrixRain.cs` tunables

## 4. Device verification

- [ ] 4.1 Build and install; record stereo captures with default settings
- [ ] 4.2 Verify no box at the depth border, no rain beyond object edges when turning, rain still on flat walls
- [ ] 4.3 Check fps is not below the current Matrix level; tune colour and strengths
