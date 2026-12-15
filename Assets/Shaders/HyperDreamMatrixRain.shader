Shader "HyperDream/MatrixRain"
{
    // The Matrix look, drawn over the (green-tinted) system passthrough:
    //  1. Scene stipple: everything in view, people included, is drawn as a fine stipple of tiny glyph dots whose
    //     density follows the camera picture's brightness (an ASCII halftone). Faces, clothes and walls read as
    //     continuous shaded surfaces; dark areas stay dark.
    //  2. Contour lines: thin glowing lines along the edges of objects (pixel-level edge detection).
    //  3. Falling rain on top, quieter: bold mosaic columns in front, fine 0/1 behind.
    // Drawn on the inside of a sphere that follows the head position (not its rotation), so everything is fixed to the
    // room's directions. Every view direction is covered, floor and ceiling included (lookups take the direction,
    // the stipple uses a cube-face grid). Depth comes from contrast: dark gaps between strands, a dimmed real view,
    // and distance fog.
    // Output is premultiplied alpha so the compositor shows it over the passthrough layer.
    Properties
    {
        _Columns ("Rain columns around the head", Float) = 200
        _Speed ("Fall speed multiplier", Float) = 1
        _Density ("Share of columns raining", Range(0, 1)) = 0.75
        _Color ("Code colour", Color) = (0.1, 1, 0.3, 1)
        _HeadColor ("Head / highlight colour", Color) = (0.85, 1, 0.9, 1)
        _Gain ("Rain brightness", Range(0, 2)) = 0.6
        _Gamma ("Output gamma", Range(1, 2.6)) = 1.6
        _Reveal ("Entering effect 0..1", Range(0, 1)) = 1
        _FillGain ("Stipple brightness", Range(0, 3)) = 2.2
        _FillScale ("Stipple grid: columns relative to the rain", Range(1, 8)) = 4
        _FillGamma ("Stipple shading curve (<1 lifts shadows)", Range(0.3, 2)) = 1.3
        _DarkCut ("Brightness below which nothing is drawn", Range(0, 0.5)) = 0.08
        _LevelHi ("Brightness that gives full stipple density", Range(0.1, 1)) = 0.7
        _LevelMax ("Cap on stipple density", Range(0.2, 1)) = 1.0
        _LineGain ("Contour line brightness", Range(0, 3)) = 1.6
        _LineLo ("Edge strength where lines begin", Range(0, 1)) = 0.12
        _LineHi ("Edge strength where lines are full", Range(0, 1)) = 0.3
        _LineWidth ("Contour line width in camera pixels", Range(0.5, 4)) = 1.5
        _BodyGain ("Whole body / animal: exposure multiplier", Range(1, 6)) = 2.5
        _FaceGain ("Face: exposure multiplier", Range(1, 6)) = 1.3
        _FaceDark ("Face: brightness below which nothing is drawn", Range(0, 0.3)) = 0.02
        _FaceHi ("Face: brightness that gives full density", Range(0.1, 1)) = 0.32
        _FaceGamma ("Face: shading curve", Range(0.3, 1.5)) = 0.8
        _FaceMax ("Face: cap on stipple density", Range(0.3, 1)) = 0.95
        _FaceLine ("Face: contour line strength (0 = none)", Range(0, 1)) = 0.5
        _FaceRain ("Face: rain strength over the face", Range(0, 1)) = 0.3
        _RainDark ("Rain brightness over dark scene", Range(0, 1.5)) = 0.3
        _RainBright ("Rain brightness over bright scene", Range(0.5, 3)) = 1.7
        _SceneTex ("Camera image (set by MatrixRain)", 2D) = "black" {}
        // Surface look (needs depth; without it the shader keeps the room-wide rain above).
        _FarDist ("Depth range (m)", Float) = 7
        _CellSize ("Code cell width on surfaces (m)", Range(0.02, 0.15)) = 0.05
        _SurfaceGain ("Surface code brightness", Range(0, 3)) = 1.5
        _CodeCap ("Cap on code brightness", Range(0.3, 2)) = 1.1
        _Cover ("How much the code covers the real picture", Range(0, 1)) = 0.5
        _SurfGamma ("Surface code gamma", Range(1, 2)) = 1.15
        _SurfDark ("Code over dark scene", Range(0, 1.5)) = 0.7
        _SurfBright ("Code over bright scene", Range(0.5, 3)) = 1.6
        _WeakCut ("Surface roughness where code is gone", Range(0.01, 0.2)) = 0.06
        _Parallax ("Fine layer depth behind the surface (cells)", Range(0, 2)) = 0.8
        _FacingShade ("Dimming of surfaces seen at a grazing angle", Range(0, 1)) = 0.6
        _HeadSpeed ("Speed of the running heads", Range(0.3, 3)) = 1
        _ShimmerRate ("Glyph changes per second", Range(0.2, 4)) = 1.5
        _LineDepth ("Depth edge line brightness", Range(0, 3)) = 0
        _Thermal ("Body glow strength", Range(0, 2)) = 0.1
        _EdgeStep ("Edge sample distance (line width)", Range(0.005, 0.05)) = 0.015
        _LineCrease ("Crease line brightness", Range(0, 3)) = 0
        _StippleGain ("Camera stipple under the code", Range(0, 1)) = 0.3
        _Specks ("Floating specks (share of cells)", Range(0, 0.3)) = 0
        _PeopleGain ("People: code brightness multiplier", Range(1, 4)) = 1
        // Depth and contrast (openspec change matrix-depth-contrast).
        _GapShare ("Share of dark columns between strands", Range(0, 0.9)) = 0.45
        _ColSpread ("Spread of column brightness (exponent)", Range(0.5, 5)) = 2.5
        _LineGlow ("Soft glow around contour lines", Range(0, 2)) = 0.6
        _EdgeFade ("Rain fade at depth edges", Range(0, 1)) = 0.8
        _DepthBorder ("Fade width at the depth field-of-view border", Range(0.01, 0.4)) = 0.08
        _BaseDim ("Dimming of the real view between strands", Range(0, 0.85)) = 0.35
        _FogNear ("Fog start (m)", Range(0, 5)) = 1.2
        _FogFar ("Fog end (m)", Range(1, 10)) = 5
        _FogMin ("Brightness left at the fog end", Range(0, 1)) = 0.2
        _NearGlow ("Glow on near stream heads", Range(0, 2)) = 0.6
        _AaPx ("Cell size on screen (px) below which glyphs fade", Range(1, 8)) = 3
        _SpeckSoft ("Speck blur (bigger and softer when near)", Range(0, 3)) = 1
        _DebugDepth ("Debug: show missing / near-clamped depth", Float) = 0
        _DotGain ("Tone dot brightness", Range(0, 3)) = 1.4
        _ToneGamma ("Tone dot mid-tone shaping", Range(0.5, 3)) = 1.6
        _DotCell ("Tone dot base screen size (px)", Range(1, 2)) = 1.5
        _DotNearA ("Tone dots begin nearer than (m)", Range(0.4, 2)) = 0.9
        _DotNearB ("Tone dots are strongest nearer than (m)", Range(0.8, 3)) = 1.4
        _DotContrast ("Tone dot local contrast strength", Range(0, 2)) = 1
        _Mask0 ("Silhouette 0", 2D) = "black" {}
        _Mask1 ("Silhouette 1", 2D) = "black" {}
        _Mask2 ("Silhouette 2", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "Queue" = "Transparent+10" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        ZWrite Off
        ZTest Always
        Cull Front
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            #include "Packages/com.meta.xr.sdk.core/Shaders/EnvironmentDepth/BiRP/EnvironmentOcclusionBiRP.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 wpos : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float _Columns, _Speed, _Density, _Gain, _Gamma, _Reveal;
            float _FillGain, _FillScale, _FillGamma, _DarkCut, _LevelHi, _LevelMax;
            float _LineGain, _LineLo, _LineHi, _LineWidth, _RainDark, _RainBright;
            float _FaceGain, _FaceDark, _FaceHi, _FaceGamma, _FaceMax, _FaceLine, _FaceRain, _BodyGain;

            // Faces found by the person detector, as ellipses in the rain's coordinates:
            // (centre yaw, centre tan(pitch), radius yaw, radius tan). Set per frame by MatrixRain.
            float _FarDist, _CellSize, _SurfaceGain, _CodeCap, _Cover, _SurfGamma, _SurfDark, _SurfBright, _WeakCut, _Parallax;
            float _Thermal, _EdgeStep, _FacingShade, _HeadSpeed, _ShimmerRate, _LineDepth, _LineCrease, _StippleGain, _Specks, _PeopleGain;
            float _LineGlow, _EdgeFade, _DepthBorder;
            float _GapShare, _ColSpread, _BaseDim, _FogNear, _FogFar, _FogMin, _NearGlow, _AaPx, _SpeckSoft, _DebugDepth;
            float _DotGain, _ToneGamma, _DotCell, _DotNearA, _DotNearB, _DotContrast;
            float _DepthOn;             // 1 when the headset's depth is available (set by MatrixRain)

            // People and animals (silhouettes from the on-device segmentation model): box in the rain's coordinates
            // (yaw01 of the lower-left corner, tan pitch there, yaw span, tan span) and the image rectangle of the box.
            sampler2D _Mask0, _Mask1, _Mask2;
            float4 _SilBox[3];
            float4 _SilView[3];
            float4 _SilK;               // (1 - 2 pad, pad) of the model input's letterbox
            float _SilCount;
            float4 _SilDist;            // distance of each silhouette from the head

            float4 _Faces[3];
            float4 _Bodies[3];      // the whole body or animal, same order and count as _Faces
            float _FaceCount;
            fixed4 _Color, _HeadColor;

            // Camera image and where it sits in the room (set per frame by MatrixRain).
            sampler2D _SceneTex;
            float4 _SceneTex_TexelSize;
            float4x4 _CamRot;           // world direction -> camera direction (inverse of the capture rotation)
            float4 _CamA;               // picture position = (a + b * x/z, c + d * y/z)
            float _SceneOn;
            float _HyperDreamExposure;      // global, set by AutoExposure

            float Hash11(float n) { return frac(sin(n * 127.1) * 43758.5453); }
            float Hash21(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Hash31(float3 p) { return frac(sin(dot(p, float3(127.1, 311.7, 74.7))) * 43758.5453); }

            // One glyph inside its cell. uv is 0..1 across the cell. style 0 = mosaic, 1 = binary 0/1.
            float Glyph(float style, float seed, float2 uv)
            {

                if (style > 1.5)
                {
                    // Stringy (living things): thin letters that fill the cell's full height, so rows join into a vertical stream, with
                    // space on both sides, like the code columns in the film.
                    float2 ps = (uv - float2(0.22, 0.0)) / float2(0.56, 1.0);
                    if (ps.x < 0.0 || ps.x > 1.0) return 0.0;
                    float2 grid = ps * float2(4.0, 7.0);
                    float2 g = floor(grid);
                    float2 f = frac(grid);
                    float bias = abs(g.x - 1.5) < 1.0 ? 0.25 : 0.0;
                    float on = step(0.5 - bias, Hash31(float3(g, seed)));
                    return on * step(0.18, f.x) * step(0.04, f.y);
                }


                float2 p = (uv - float2(0.14, 0.10)) / float2(0.72, 0.80);
                if (p.x < 0.0 || p.x > 1.0 || p.y < 0.0 || p.y > 1.0) return 0.0;
                if (style < 0.5)
                {
                    // Mosaic: 5x7 random pixels, biased to a vertical stroke, small gaps between pixels.
                    float2 grid = p * float2(5.0, 7.0);
                    float2 g = floor(grid);
                    float2 f = frac(grid);
                    float bias = abs(g.x - 2.0) < 0.5 ? 0.3 : 0.0;
                    float on = step(0.5 - bias, Hash31(float3(g, seed)));
                    float gap = step(0.12, f.x) * step(0.12, f.y);
                    return on * gap;
                }

                // Binary: a 0 (ring) or a 1 (bar with a small flag).
                float2 q = p - 0.5;
                float isOne = step(0.5, Hash21(float2(seed, 3.7)));
                float ring = abs(length(q / float2(0.34, 0.46)) - 1.0) < 0.28 ? 1.0 : 0.0;
                float bar = abs(q.x) < 0.09 ? 1.0 : 0.0;
                float flag = (q.y > 0.18 && q.x < 0.0 && q.x > -0.22 && abs(q.y - 0.18 + q.x * 0.9) < 0.1) ? 1.0 : 0.0;
                return isOne > 0.5 ? max(bar, flag) : ring;
            }

            // Where a room direction lands in the camera picture. Returns (u, v, weight): weight is 0 outside the
            // camera's view and fades in over the picture's border, so nothing has a hard edge.
            // Takes a room direction (any length), so it works at the zenith and the nadir too.
            float3 ScenePointDir(float3 dw)
            {
                if (_SceneOn < 0.5) return float3(0.0, 0.0, 0.0);
                float3 dc = mul((float3x3)_CamRot, normalize(dw));
                if (dc.z < 0.1) return float3(0.0, 0.0, 0.0);
                float2 vp = float2(_CamA.x + _CamA.y * dc.x / dc.z, _CamA.z + _CamA.w * dc.y / dc.z);
                float edge = min(min(vp.x, 1.0 - vp.x), min(vp.y, 1.0 - vp.y));
                if (edge <= 0.0) return float3(0.0, 0.0, 0.0);
                return float3(vp, saturate(edge / 0.08));
            }

            float3 ScenePoint(float yaw01, float tanPitch)
            {
                float a = (yaw01 - 0.5) * 6.2831853;
                return ScenePointDir(float3(sin(a), tanPitch, cos(a)));
            }

            float Lum(float2 uv)
            {
                return dot(tex2Dlod(_SceneTex, float4(uv, 0, 0)).rgb, float3(0.299, 0.587, 0.114));
            }

            float Exposure() { return _HyperDreamExposure > 0.0 ? _HyperDreamExposure : 1.0; }

            // Cheap lookup for the rain: (brightness 0..1, weight).
            float2 SceneBrightnessDir(float3 d)
            {
                float3 sp = ScenePointDir(d);
                if (sp.z <= 0.0) return float2(0.0, 0.0);
                return float2(saturate(Lum(sp.xy) * Exposure()), sp.z);
            }

            float2 SceneBrightness(float yaw01, float tanPitch)
            {
                float a = (yaw01 - 0.5) * 6.2831853;
                return SceneBrightnessDir(float3(sin(a), tanPitch, cos(a)));
            }

            // One layer of rain columns. Returns (colour * intensity, intensity).
            float4 Rain(float yaw01, float tanPitch, float cols, float seed, float speedMul, float gain, float style)
            {
                float colF = yaw01 * cols;
                float colId = floor(colF);
                float cu = frac(colF);

                float cellH = 1.35 * 6.2831853 / cols;      // row height in tan units
                float rowF = tanPitch / cellH;
                float rowId = floor(rowF);
                float cv = frac(rowF);

                // Entering effect: columns switch on one after another as _Reveal grows.
                if (Hash11(colId * 1.7 + seed) > _Density * _Reveal) return float4(0, 0, 0, 0);

                float speed = lerp(5.0, 18.0, Hash11(colId * 3.1 + seed)) * _Speed * speedMul;   // rows per second
                float len = lerp(10.0, 40.0, Hash11(colId * 5.3 + seed));
                const float LOOP = 64.0;
                float phase = Hash11(colId * 7.7 + seed) * 7.0;
                float head = frac(phase - _Time.y * speed / LOOP) * LOOP;
                float dist = frac((rowId - head) / LOOP) * LOOP;        // rows above the head (the trail)
                if (dist > len) return float4(0, 0, 0, 0);

                float trail = pow(1.0 - dist / len, 1.6);
                float isHead = dist < 1.0 ? 1.0 : 0.0;

                // Glyphs re-roll slowly so trails shimmer.
                float roll = floor(_Time.y * 0.9 + Hash21(float2(colId, rowId)) * 7.0);
                float seedG = roll + Hash21(float2(rowId, colId * 0.37)) * 100.0 + seed * 13.0;
                float glyph = Glyph(style, seedG, float2(cu, cv));
                if (glyph <= 0.0) return float4(0, 0, 0, 0);

                float intensity = (isHead > 0.5 ? 1.6 : trail) * glyph * gain;

                // Bolder where the camera sees something bright, fainter where it is dark.
                float2 scene = SceneBrightness((colId + 0.5) / cols, (rowId + 0.5) * cellH);
                float boost = lerp(_RainDark, _RainBright, smoothstep(0.04, 0.5, scene.x));
                intensity *= lerp(1.0, boost, scene.y);

                float3 tint = isHead > 0.5 ? _HeadColor.rgb : _Color.rgb;
                return float4(tint * intensity, intensity);
            }

            // 0..1: how much this direction is inside a detected face. Soft edge, so there is no visible outline of the
            // face area; the stipple just gets denser and brighter towards the face.
            float FaceMask(float yaw01, float tanPitch)
            {
                float m = 0.0;
                for (int i = 0; i < 3; i++)
                {
                    if (i >= (int)_FaceCount) break;
                    float4 f = _Faces[i];
                    float dy = (yaw01 - f.x) / max(f.z, 0.0001);
                    float dt = (tanPitch - f.y) / max(f.w, 0.0001);
                    m = max(m, 1.0 - smoothstep(0.7, 1.25, sqrt(dy * dy + dt * dt)));
                }
                return m;
            }

            // 0..1: how much this direction is inside a detected body (or animal). A wide soft edge: the person is lifted
            // out of the scene as a whole, without any outline.
            float BodyMask(float yaw01, float tanPitch)
            {
                float m = 0.0;
                for (int i = 0; i < 3; i++)
                {
                    if (i >= (int)_FaceCount) break;
                    float4 b = _Bodies[i];
                    if (b.z <= 0.0 || b.w <= 0.0) continue;
                    float dy = (yaw01 - b.x) / b.z;
                    float dt = (tanPitch - b.y) / b.w;
                    m = max(m, 1.0 - smoothstep(0.55, 1.15, sqrt(dy * dy + dt * dt)));
                }
                return m;
            }

            // Yaw and tan(pitch) of a room direction, for the face and body masks.
            float2 YawTan(float3 d)
            {
                return float2(atan2(d.x, d.z) * 0.15915494 + 0.5, d.y / max(length(d.xz), 0.0001));
            }

            // Scene stipple on one face of a cube around the head (ax = face axis, tu/tv = its in-face axes): a fine grid
            // of cells, each with 3x4 tiny dots; a dot is lit when a hash is below the cell's brightness, so shading is
            // carried by dot density (an ASCII halftone of the camera picture). The cube grid has no pole, so the ceiling
            // and the floor get the same stipple as a wall. Over a face the exposure is raised and the density curve opened up.
            float4 StippleOnFace(float3 d, float3 ax, float3 tu, float3 tv, float faceId)
            {
                float cols = _Columns * _FillScale;
                float cellW = 8.0 / cols;                     // a face spans 90 degrees: about a quarter of the columns
                float cellH = cellW * 1.35;
                float2 uv = float2(dot(d, tu), dot(d, tv)) / max(dot(d, ax), 0.0001);
                float colF = uv.x / cellW, rowF = uv.y / cellH;
                float colId = floor(colF) + faceId * 1013.0;
                float rowId = floor(rowF);
                float cu = frac(colF), cv = frac(rowF);

                float3 cd = ax + tu * ((floor(colF) + 0.5) * cellW) + tv * ((rowId + 0.5) * cellH);
                float3 sp = ScenePointDir(cd);
                if (sp.z <= 0.0) return float4(0, 0, 0, 0);

                float l = Lum(sp.xy) * Exposure();
                float2 cyt = YawTan(normalize(cd));
                // A detected person or animal is lifted out of the scene: exposure up over the whole body.
                if (_FaceCount > 0.5) l *= lerp(1.0, _BodyGain, BodyMask(cyt.x, cyt.y));
                float levelScene = min(pow(saturate((l - _DarkCut) / max(_LevelHi - _DarkCut, 0.01)), _FillGamma), _LevelMax);

                float face = FaceMask(cyt.x, cyt.y);
                float level = levelScene;
                if (face > 0.0)
                {
                    float lf = l * _FaceGain;
                    float levelFace = min(pow(saturate((lf - _FaceDark) / max(_FaceHi - _FaceDark, 0.01)), _FaceGamma), _FaceMax);
                    level = lerp(levelScene, levelFace, face);
                }
                if (level <= 0.0) return float4(0, 0, 0, 0);

                // 3x4 dots per cell, re-rolled a few times a second so the stipple shimmers a little.
                float2 grid = float2(cu, cv) * float2(3.0, 4.0);
                float2 g = floor(grid);
                float2 f = frac(grid);
                float roll = floor(_Time.y * 3.0 + Hash21(float2(colId, rowId)) * 5.0);
                float on = step(Hash31(float3(g + float2(colId, rowId) * 7.0, roll)), level);
                float dotMask = step(0.18, f.x) * step(0.18, f.y);   // small gaps keep the dots separate

                float intensity = on * dotMask * (0.3 + 0.7 * level) * sp.z * _FillGain * _Reveal;
                float3 tint = lerp(_Color.rgb, _HeadColor.rgb, level * level * 0.5);
                return float4(tint * intensity, intensity);
            }

            // Cube face of a direction: axis, in-face axes and an id. Walls keep v pointing up; floor and ceiling use x and z.
            void CubeFace(float3 d, int k, out float3 ax, out float3 tu, out float3 tv, out float id)
            {
                if (k == 0)      { ax = float3(sign(d.x), 0, 0); tu = float3(0, 0, 1); tv = float3(0, 1, 0); id = 1.0 + step(0.0, d.x); }
                else if (k == 1) { ax = float3(0, sign(d.y), 0); tu = float3(1, 0, 0); tv = float3(0, 0, 1); id = 3.0 + step(0.0, d.y); }
                else             { ax = float3(0, 0, sign(d.z)); tu = float3(1, 0, 0); tv = float3(0, 1, 0); id = 5.0 + step(0.0, d.z); }
            }

            float4 SceneStipple(float3 d)
            {
                if (_SceneOn < 0.5) return float4(0, 0, 0, 0);
                float3 a = abs(d);
                int k1 = a.x >= a.y && a.x >= a.z ? 0 : (a.y >= a.z ? 1 : 2);
                float3 r = float3(k1 == 0 ? -1.0 : a.x, k1 == 1 ? -1.0 : a.y, k1 == 2 ? -1.0 : a.z);
                int k2 = r.x >= r.y && r.x >= r.z ? 0 : (r.y >= r.z ? 1 : 2);
                float m1 = max(max(a.x, a.y), a.z), m2 = max(max(r.x, r.y), r.z);
                float3 ax, tu, tv; float id;
                CubeFace(d, k1, ax, tu, tv, id);
                float4 s1 = StippleOnFace(d, ax, tu, tv, id);
                // Near a face border, blend in the neighbouring face's grid so the seam does not show.
                float w = 0.5 * smoothstep(0.92, 1.0, m2 / max(m1, 0.0001));
                if (w > 0.001)
                {
                    CubeFace(d, k2, ax, tu, tv, id);
                    s1 = lerp(s1, StippleOnFace(d, ax, tu, tv, id), w);
                }
                return s1;
            }

            // Thin glowing contour lines at object edges, from the picture's brightness gradient at pixel resolution.
            float4 ContourLine(float3 d, float faceMask, float widthMul)
            {
                float3 sp = ScenePointDir(d);
                if (sp.z <= 0.0) return float4(0, 0, 0, 0);

                float2 o = _SceneTex_TexelSize.xy * _LineWidth * widthMul;
                float e = Exposure();
                float gx = (Lum(sp.xy + float2(o.x, 0)) - Lum(sp.xy - float2(o.x, 0))) * e;
                float gy = (Lum(sp.xy + float2(0, o.y)) - Lum(sp.xy - float2(0, o.y))) * e;
                float lineAmount = smoothstep(_LineLo, _LineHi, sqrt(gx * gx + gy * gy));
                // Fewer contour lines over a face: they cut up the stipple that draws it.
                lineAmount *= lerp(1.0, _FaceLine, faceMask);
                float intensity = lineAmount * sp.z * _LineGain * _Reveal;
                return float4(lerp(_Color.rgb, _HeadColor.rgb, 0.35) * intensity, intensity);
            }

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.wpos = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            // ---------------------------------------------------------------------------------------------------------
            // Surface look: the code is laid on the real surfaces. Depth gives each pixel's surface point and normal; the
            // code's coordinates come from that point in the room, so it stays fixed to the surfaces when the head moves.
            // ---------------------------------------------------------------------------------------------------------

            // Depth with the edge errors removed (same as the Minecraft filter): five taps, nearest and farthest dropped.
            float DepthAt(float2 uv)
            {
                float2 e = _EnvironmentDepthTexture_TexelSize.xy;
                float a = min(SampleEnvironmentDepthLinear(uv), _FarDist);
                float b = min(SampleEnvironmentDepthLinear(uv + float2(e.x, 0.0)), _FarDist);
                float c = min(SampleEnvironmentDepthLinear(uv - float2(e.x, 0.0)), _FarDist);
                float d = min(SampleEnvironmentDepthLinear(uv + float2(0.0, e.y)), _FarDist);
                float f = min(SampleEnvironmentDepthLinear(uv - float2(0.0, e.y)), _FarDist);
                float mn = min(min(min(a, b), min(c, d)), f);
                float mx = max(max(max(a, b), max(c, d)), f);
                return (a + b + c + d + f - mn - mx) / 3.0;
            }

            // Surface point on the eye ray through world point W. Returns the depth along the depth camera's axis.
            static float gBorder;      // 0..1: 0 outside / at the border of the depth field of view (set by the smooth call)
            float SurfaceAt(float3 O, float3 W, bool smoothDepth, out float3 P)
            {
                float4 D = mul(_EnvironmentDepthReprojectionMatrices[unity_StereoEyeIndex], float4(W, 1.0));
                float dw = max(abs(D.w), 0.001);
                float2 duv = (D.xy / D.w + 1.0) * 0.5;
                if (smoothDepth) gBorder = D.w > 0.0 ? saturate(min(min(duv.x, 1.0 - duv.x), min(duv.y, 1.0 - duv.y)) / _DepthBorder) : 0.0;
                float z = smoothDepth ? DepthAt(duv) : min(SampleEnvironmentDepthLinear(duv), _FarDist);
                // Around a person or an object the depth has a thin ring with no value (it reads as far away), which left a black
                // band of missing code. Fill it from the farthest valid neighbour a few texels away, so the surface behind carries on
                // right up to the edge; a wide hole (a real far area) stays empty.
                if (z >= _FarDist - 0.08)
                {
                    float2 te = _EnvironmentDepthTexture_TexelSize.xy * 12.0;
                    float best = -1.0;
                    float s0 = SampleEnvironmentDepthLinear(duv + float2(te.x, 0.0));  if (s0 < _FarDist - 0.08) best = max(best, s0);
                    float s1 = SampleEnvironmentDepthLinear(duv - float2(te.x, 0.0));  if (s1 < _FarDist - 0.08) best = max(best, s1);
                    float s2 = SampleEnvironmentDepthLinear(duv + float2(0.0, te.y));  if (s2 < _FarDist - 0.08) best = max(best, s2);
                    float s3 = SampleEnvironmentDepthLinear(duv - float2(0.0, te.y));  if (s3 < _FarDist - 0.08) best = max(best, s3);
                    float s4 = SampleEnvironmentDepthLinear(duv + te * 0.7);  if (s4 < _FarDist - 0.08) best = max(best, s4);
                    float s5 = SampleEnvironmentDepthLinear(duv - te * 0.7);  if (s5 < _FarDist - 0.08) best = max(best, s5);
                    float s6 = SampleEnvironmentDepthLinear(duv + float2(te.x, -te.y) * 0.7);  if (s6 < _FarDist - 0.08) best = max(best, s6);
                    float s7 = SampleEnvironmentDepthLinear(duv + float2(-te.x, te.y) * 0.7);  if (s7 < _FarDist - 0.08) best = max(best, s7);
                    if (best > 0.0) z = best;
                }
                z = clamp(z, 0.2, _FarDist);
                P = O + (W - O) * (z / dw);
                return z;
            }

            // Code on one surface, fixed in the room. Vertical surfaces: columns that fall, in perspective (columns are
            // cells along the wall, the wall direction snapped to 15 degree steps so they do not shimmer). Floor and
            // ceiling: streaks along the world axis nearest the view direction, running towards the wearer.
            // Must be called outside divergent branches (it takes screen derivatives).
            // Returns (intensity, head flag, head cell glow, anti-alias fade).
            float4 CodeLayer(float3 P, float3 N, float3 d, float cw, float seed, float speedMul, float style, float allDown)
            {
                float ch = cw * 1.4;
                // Both mappings are worked out without branching, so the screen derivatives below are defined everywhere.
                bool flat = abs(N.y) > 0.65;
                bool alongZ = abs(d.z) > abs(d.x);
                float sgn = (alongZ ? d.z : d.x) >= 0.0 ? 1.0 : -1.0;
                const float AZ = 0.2617994;
                float azq = round(atan2(N.x, N.z) / AZ);
                float2 tg = float2(cos(azq * AZ), -sin(azq * AZ));
                float colF = flat ? (alongZ ? P.x : P.z) / cw : dot(P.xz, tg) / cw;
                float rowF = flat ? (alongZ ? P.z : P.x) * sgn / ch : P.y / ch;
                float colSeed = floor(colF) + (flat ? (alongZ ? 977.0 : 1583.0) : azq * 131.0);
                float rowId = floor(rowF);
                float2 cell = float2(frac(colF), frac(rowF));

                // Cell size on screen along both directions. Where a cell gets smaller than _AaPx pixels (grazing floors,
                // curved sofas, far walls) the glyphs fade to a dim even tone instead of forming swirl and ring moire.
                float2 fw = float2(fwidth(colF), fwidth(rowF));
                float cellPx = 1.0 / max(max(fw.x, fw.y), 1e-4);
                float aa = smoothstep(_AaPx * 0.5, _AaPx, cellPx);

                float hc = Hash11(colSeed * 1.7 + seed);
                float gapCut = 1.0 - _GapShare;
                if (hc > lerp(gapCut, min(gapCut, 0.66), allDown)) return float4(0.0, 0.0, 0.0, aa);   // dark gaps between columns (more on living things)

                // Each column has its own character, as in the film: its own speed (slow and fast columns side by side), its
                // own loop length (some columns show a head only now and then, others carry several), and a second, shorter
                // stream at a different speed running in the same column.
                float LOOP = lerp(36.0, 120.0, Hash11(colSeed * 11.3 + seed));
                float sp = lerp(3.0, 26.0, pow(Hash11(colSeed * 3.1 + seed), 1.3)) * _HeadSpeed * speedMul;   // rows per second
                float len = lerp(8.0, 44.0, Hash11(colSeed * 5.3 + seed)) * lerp(1.0, 0.55, allDown);
                float phase = Hash11(colSeed * 7.7 + seed) * LOOP;
                float dir = (allDown < 0.5 && Hash11(colSeed * 19.3 + seed) < 0.35) ? -1.0 : 1.0;      // about a third of the columns run upward (not on living things)
                float head = frac((phase - dir * _Time.y * sp) / LOOP) * LOOP;
                float dist = frac((dir * (rowId - head)) / LOOP) * LOOP;     // rows behind the head (the trail)
                float trail = dist < len ? pow(1.0 - dist / len, 1.6) : 0.0;
                float isHead = dist < 1.0 ? 1.0 : 0.0;

                float sp2 = lerp(2.0, 20.0, Hash11(colSeed * 13.7 + seed)) * _HeadSpeed * speedMul;
                float len2 = len * 0.45;
                float dir2 = (allDown < 0.5 && Hash11(colSeed * 23.9 + seed) < 0.35) ? -1.0 : 1.0;
                float head2 = frac((Hash11(colSeed * 17.1 + seed) * LOOP - dir2 * _Time.y * sp2) / LOOP) * LOOP;
                float dist2 = frac((dir2 * (rowId - head2)) / LOOP) * LOOP;
                float trail2 = dist2 < len2 ? pow(1.0 - dist2 / len2, 1.6) * 0.7 : 0.0;
                float isHead2 = dist2 < 1.0 ? 0.8 : 0.0;
                trail = max(trail, trail2);
                isHead = max(isHead, isHead2);

                float roll = floor(_Time.y * _ShimmerRate + Hash21(float2(colSeed, rowId)) * 7.0);
                float seedG = roll + Hash21(float2(rowId, colSeed * 0.37)) * 100.0 + seed * 13.0;
                float g = lerp(0.35, Glyph(style, seedG, cell), aa);
                float colGain = 0.25 + pow(Hash11(colSeed * 9.1 + seed), _ColSpread);   // columns differ in brightness

                // Bright moments: now and then a glyph inside a lit column flashes white for a moment (a few per second
                // across the surface), not only at the heads.
                float flashRoll = floor(_Time.y * 5.0 + Hash21(float2(colSeed * 0.71, rowId)) * 9.0);
                float flash = (trail > 0.05 && Hash21(float2(rowId * 1.37 + flashRoll, colSeed)) > 0.985) ? 1.0 : 0.0;

                float inten = g * (0.22 + trail + isHead * 1.4 + flash * 2.0) * colGain;
                float2 q = (cell - 0.5) * float2(1.0, 0.75);
                float halo = isHead * exp(-dot(q, q) * 6.0) * colGain;    // soft glow around a head cell, wider than the glyph
                return float4(inten, max(isHead, flash) * g, halo * aa, aa);
            }

            // Soft bright glyph specks drifting in the air in front of the surface (depth-of-field look): a few thin
            // slices through the room, each a hashed 3D grid of small soft discs that slowly sink.
            float Specks(float3 O, float3 d, float dist)
            {
                float acc = 0.0;
                for (int k = 0; k < 3; k++)
                {
                    float r = 0.8 + k * 0.9;
                    if (r > dist) break;
                    float3 Q = O + d * r;
                    Q.y += _Time.y * 0.12;
                    float cs = 0.28 + 0.1 * k;
                    float3 id = floor(Q / cs);
                    if (Hash31(id + k * 17.0) > _Specks) continue;
                    // Centre kept in the middle of its cell, so the blur never gets cut at the cell border.
                    float3 c = (id + 0.25 + 0.5 * float3(Hash31(id + 3.1), Hash31(id + 7.7), Hash31(id + 11.3))) * cs;
                    // Out-of-focus look: nearer specks are bigger and softer, and dimmer per area so they do not flare.
                    float rad = cs * lerp(0.12, 0.25, saturate(_SpeckSoft / r));
                    float dd = saturate(length(Q - c) / rad);
                    float blur = (1.0 - dd * dd); blur *= blur;
                    acc += blur * (0.5 + 0.5 * Hash31(id + 5.5)) * (cs * 0.15 / rad);
                }
                return acc;
            }

            // Silhouette lookup: raw mask value (0..1) at a position in the box (u, v in 0..1), 0 outside the box.
            float MaskAt(sampler2D tex, float4 view, float u, float v)
            {
                if (u < 0.0 || u > 1.0 || v < 0.0 || v > 1.0) return 0.0;
                float2 vw = view.xy + float2(u, v) * view.zw;
                return tex2Dlod(tex, float4(vw.x, vw.y * _SilK.x + _SilK.y, 0, 0)).r;
            }

            // One silhouette: (raw mask, halo). The box is placed in the room (yaw, tan pitch), the box position maps to
            // the image rectangle, and that to the mask, like the outline shader does. Halo = mask blurred outward.
            float2 SlotMask(sampler2D tex, float4 box, float4 view, float yaw01, float tanPitch)
            {
                float dy = yaw01 - box.x;
                dy -= round(dy);
                float u = dy / box.z;
                float v = (tanPitch - box.y) / box.w;
                if (u < -0.2 || u > 1.2 || v < -0.2 || v > 1.2) return float2(0.0, 0.0);
                float m = MaskAt(tex, view, u, v);
                float h = MaskAt(tex, view, u + 0.07, v) + MaskAt(tex, view, u - 0.07, v)
                        + MaskAt(tex, view, u, v + 0.07) + MaskAt(tex, view, u, v - 0.07);
                return float2(m, saturate(h * 0.25));                      // (mask, blurred mask: 1 deep inside, falls off at the edge)
            }

            // (mask, halo, distance of the strongest silhouette from the head).
            float3 SilhouetteAt(float yaw01, float tanPitch)
            {
                float3 r = float3(0.0, 0.0, 0.0);
                int n = (int)_SilCount;
                if (n > 0) { float2 a = SlotMask(_Mask0, _SilBox[0], _SilView[0], yaw01, tanPitch); if (a.x > r.x) r.z = _SilDist.x; r.xy = float2(max(r.x, a.x), max(r.y, a.y)); }
                if (n > 1) { float2 a = SlotMask(_Mask1, _SilBox[1], _SilView[1], yaw01, tanPitch); if (a.x > r.x) r.z = _SilDist.y; r.xy = float2(max(r.x, a.x), max(r.y, a.y)); }
                if (n > 2) { float2 a = SlotMask(_Mask2, _SilBox[2], _SilView[2], yaw01, tanPitch); if (a.x > r.x) r.z = _SilDist.z; r.xy = float2(max(r.x, a.x), max(r.y, a.y)); }
                return r;
            }
            float4 SurfaceLook(float3 O, float3 W, float yaw01, float tanPitch, float2 pixel)
            {
                float3 d = normalize(W - O);
                float3 P;
                float z = SurfaceAt(O, W, true, P);
                float dist = length(P - O);
                bool hit = z < _FarDist - 0.08;

                // Normal and roughness from four neighbouring depth taps (about 4 depth texels away on the sphere).
                float3 T1 = normalize(cross(float3(0.0, 1.0, 0.0), d));
                float3 T2 = cross(d, T1);
                float s = _EdgeStep * length(W - O);
                float3 Pa, Pb, Pc, Pd;
                float za = SurfaceAt(O, W + T1 * s, false, Pa);
                float zb = SurfaceAt(O, W - T1 * s, false, Pb);
                float zc = SurfaceAt(O, W + T2 * s, false, Pc);
                float zd = SurfaceAt(O, W - T2 * s, false, Pd);
                float3 N = cross(Pa - Pb, Pc - Pd);
                N = dot(N, N) > 1e-10 ? normalize(N) : -d;
                if (dot(N, d) > 0.0) N = -N;
                // Second difference of depth: about 0 on a flat surface (also a slanted one), large at creases and edges.
                float r = max(abs((za - z) - (z - zb)), abs((zc - z) - (z - zd))) / max(z, 0.2);
                float edge = smoothstep(_WeakCut * 2.5, _WeakCut * 4.0, r);
                float crease = smoothstep(_WeakCut, _WeakCut * 2.0, r) * (1.0 - edge);
                float plane = max(1.0 - smoothstep(_WeakCut * 0.4, _WeakCut, r), 0.3);   // rough surfaces keep dimmer code, never blank

                // Entering: a front of code falls down the view, converting what is above it.
                float jit = (Hash11(floor(yaw01 * 140.0)) - 0.5) * 0.5;
                float front = lerp(1.15, -1.7, _Reveal);
                float vis = smoothstep(front, front + 0.3, d.y + jit);

                float3 silf = SilhouetteAt(yaw01, tanPitch);
                float2 sil = silf.xy;
                // Living things (people, animals) are only marked, not redrawn: inside their zone the picture-based detail lines are
                // drawn bolder and the tone dots stronger. Everything else about them is as for any other object, so a slow mask
                // cannot show as a shape of its own.
                float zone = smoothstep(0.1, 0.4, sil.y);
                float body = smoothstep(0.35, 0.65, sil.x);                  // inside the living thing: its code is a flat top-to-bottom rain
                float rim = saturate(1.0 - abs(sil.x - 0.5) * 5.0) * step(0.05, sil.x);
                float core = smoothstep(0.55, 1.0, sil.y) * body;             // 1 deep inside the body, 0 at its edge
                float ndvShade = saturate(abs(dot(N, d)));                 // shading comes from the measured normal
                // The depth often has no value on a moving person: then the body sits at the distance the detector placed it.
                if (body > 0.5 && !hit && silf.z > 0.3) { hit = true; dist = silf.z; P = O + d * silf.z; }
                // A living body is rough in depth: lay its code on a vertical, camera-facing surface so the columns run
                // down the body and stay readable; the measured normal still gives the shading.
                N = normalize(lerp(N, normalize(float3(-d.x, 0.0, -d.z) + 1e-5), body));
                float ndv = saturate(abs(dot(N, d)));
                float2 sb = SceneBrightnessDir(d);
                float boost = lerp(1.0, lerp(_SurfDark, _SurfBright, smoothstep(0.04, 0.5, sb.x)), sb.y);
                boost = lerp(boost, max(boost, 1.3), body);                  // a body is lit however dark the room

                // People and animals: luminous code figures.

                // Distance fog: code, lines and stipple dim towards black with distance (lines keep a higher floor), and
                // near stream heads glow. This is what separates near and far surfaces.
                float fog01 = 1.0 - smoothstep(_FogNear, _FogFar, hit ? dist : _FarDist);
                float fog = lerp(_FogMin, 1.0, fog01);
                float lineFog = lerp(min(1.0, _FogMin * 2.0), 1.0, fog01);
                float nearHead = 1.0 - smoothstep(0.6, 1.5, dist);

                // On a body the glyphs keep a fine, fixed size on screen (they shrink as the person comes closer), like the film.
                // The nearer a surface, the finer the code (down to 1 cm cells at arm's length), so close up a face or a hand shows
                // detail; beyond about 2.5 m the cells keep their normal size. No person detection involved: any surface does this.
                // The layers are worked out outside the hit branch: they take screen derivatives.
                float nearMix = 1.0 - smoothstep(1.0, 2.6, dist);
                float cw = lerp(_CellSize, clamp(dist * 0.011, 0.010, _CellSize), nearMix);
                float4 a = CodeLayer(P, N, d, cw, 31.0, 1.0, 2.0 * step(0.5, body), step(0.5, body));      // stringy glyphs on living things, all falling
                float4 b = CodeLayer(P - N * (_Parallax * cw), N, d, cw * 0.5, 47.0, 0.7, lerp(1.0, 2.0, step(0.5, body)), step(0.5, body));

                float inten = 0.0, head = 0.0, headGlow = 0.0;
                if (hit)
                {
                    inten = a.x + 0.5 * b.x;
                    head = saturate(a.y + b.y) * fog01;               // far heads lose their white: far code is plain dim green
                    headGlow = a.z * nearHead * _NearGlow * boost;
                    float range = fog;
                    float facing = lerp(1.0 - _FacingShade, 1.0, ndv);
                    // Body: lit from the edges like the film figures (brighter where the surface turns away), shaded in the middle.
                    facing = lerp(facing, 0.6 + 0.8 * pow(1.0 - core, 1.3) + 0.25 * core, body);
                    inten *= max(plane, body) * range * facing * boost * _SurfaceGain;
                    inten *= lerp(1.0, _PeopleGain, body);
                    if (body > 0.01)
                    {
                        // Mild shading from the camera picture: lit skin and clothes read brighter, hair and shadow darker (volume).
                        float3 spb = ScenePointDir(d);
                        float lum = spb.z > 0.0 ? saturate(Lum(spb.xy) * Exposure()) : 0.5;
                        float darkness = 1.0 - smoothstep(0.08, 0.35, lum);      // the rain shows only in the dark parts; lit parts keep just lines and dots
                        inten *= lerp(1.0, 0.04 + 1.3 * darkness, body);
                    }
                    inten = lerp(inten, min(inten, 0.7), body);      // body code stays below white
                    // Close up the picture shows through the code a little: lit skin carries more, hair and shadow less, so a face and
                    // hands read in the rain. Only within about 2.5 m, so walls in the distance stay as they are.
                    if (nearMix > 0.01)
                    {
                        float3 spn = ScenePointDir(d);
                        float lumN = spn.z > 0.0 ? saturate(Lum(spn.xy) * Exposure()) : 0.5;
                        inten *= lerp(1.0, 0.4 + 1.0 * lumN, nearMix * 0.8);
                    }
                }
                // Rain only on the inside of surfaces: gone at depth jumps (object edges) and at the depth field-of-view border.
                float keep = (1.0 - _EdgeFade * edge) * gBorder;
                inten *= keep;
                inten = _CodeCap * (1.0 - exp(-inten / _CodeCap));              // soft cap: never washes the picture out

                float lineD = edge * (hit || z < _FarDist ? 1.0 : 0.0) * _LineDepth + crease * _LineCrease;
                float thermal = 0.0;
                float glow = 0.0;
                float3 thermalCol = _Color.rgb;
                float figure = 0.0;
                float spk = Specks(O, d, hit ? dist : _FarDist) * 1.2;

                float4 stipple = SceneStipple(d) * fog;
                float faceM = FaceMask(yaw01, tanPitch);
                float4 lines = ContourLine(d, faceM, 1.0);
                if (zone > 0.01) lines = lerp(lines, ContourLine(d, faceM, 2.8) * 1.9, zone);      // bolder lines on living things
                lines += ContourLine(d, faceM, 4.0) * (_LineGlow * 0.5);      // soft halo: a wider, weaker sample in the same pass
                lines *= lineFog;
                lineD *= lineFog * gBorder;

                // Tone dots for depth holes and very near surfaces. This is screen-fixed and uses no recognition or tracking.
                float dotNear = 1.0 - smoothstep(_DotNearA, _DotNearB, dist);
                float missDots = hit ? 0.0 : 1.0;
                float unstable = edge * smoothstep(0.02, 0.12, r);
                float wDots = saturate(max(missDots, max(dotNear, unstable)));
                wDots = smoothstep(0.0, 1.0, wDots);

                float dotAlpha = 0.0;
                float3 dotCol = float3(0.0, 0.0, 0.0);
                float3 sp = ScenePoint(yaw01, tanPitch);
                if (sp.z > 0.0)
                {
                    float lum = Lum(sp.xy) * Exposure();
                    float blur = 0.0;
                    float2 e = _SceneTex_TexelSize.xy * 18.0;
                    blur += Lum(tex2D(_SceneTex, sp.xy + float2(e.x, 0.0)).rgb) * Exposure();
                    blur += Lum(tex2D(_SceneTex, sp.xy - float2(e.x, 0.0)).rgb) * Exposure();
                    blur += Lum(tex2D(_SceneTex, sp.xy + float2(0.0, e.y)).rgb) * Exposure();
                    blur += Lum(tex2D(_SceneTex, sp.xy - float2(0.0, e.y)).rgb) * Exposure();
                    blur += Lum(tex2D(_SceneTex, sp.xy + e).rgb) * Exposure();
                    blur += Lum(tex2D(_SceneTex, sp.xy - e).rgb) * Exposure();
                    blur += Lum(tex2D(_SceneTex, sp.xy + float2(e.x, -e.y)).rgb) * Exposure();
                    blur += Lum(tex2D(_SceneTex, sp.xy + float2(-e.x, e.y)).rgb) * Exposure();
                    blur *= 0.125;
                    float lo = saturate(blur - 0.12 * _DotContrast);
                    float hi = saturate(blur + 0.22 * _DotContrast);
                    float lc = saturate((lum - lo) / max(hi - lo, 0.02));
                    float tone = pow(lc, _ToneGamma);

                    float px = lerp(_DotCell, 1.0, dotNear);
                    float2 cell = floor(pixel / max(px, 1.0));
                    float h = Hash21(cell);
                    if (h < tone)
                    {
                        float2 f = frac(pixel / max(px, 1.0));
                        float rdot = length(f - 0.5) * 2.0;
                        dotAlpha = smoothstep(1.0, 0.72, rdot) * saturate(tone * _DotGain);
                        dotCol = lerp(_Color.rgb, _HeadColor.rgb, 0.18 + 0.82 * tone);
                    }
                }

                float3 tint = lerp(_Color.rgb, _HeadColor.rgb, head);
                float3 surfaceCol = tint * inten * (1.0 - wDots);
                float3 col = surfaceCol
                           + lerp(_Color.rgb, _HeadColor.rgb, 0.35) * (lineD + figure) + thermalCol * (thermal + glow)
                           + stipple.rgb * _StippleGain * (1.0 + 3.0 * zone) + lines.rgb
                           + _HeadColor.rgb * (spk + headGlow);
                col = lerp(col, col + dotCol * dotAlpha, wDots);
                col *= vis;
                col = pow(saturate(col), _SurfGamma);
                float alpha = saturate(max(max(col.r, col.g), col.b) * 1.2) * _Cover;
                // Dark base: where depth finds a surface, the passthrough between the strands is dimmed (black at a capped
                // alpha), so the code stands out as bright strands on a dark room. Never full black: the room stays readable.
                alpha = max(alpha, min(_BaseDim, 0.85) * (hit ? 1.0 : 0.0) * vis * keep);

                // Debug (tune.json debugDepth): red = depth at the near clamp (0.2 m), blue = no depth (far or missing).
                if (_DebugDepth > 0.5)
                {
                    if (z <= 0.2001) return float4(0.6, 0.0, 0.0, 0.6);
                    if (!hit) return float4(0.0, 0.0, 0.6, 0.6);
                }
                return float4(col, alpha);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 centre = float3(unity_ObjectToWorld._m03, unity_ObjectToWorld._m13, unity_ObjectToWorld._m23);
                float3 d = normalize(i.wpos - centre);
                float yaw01 = atan2(d.x, d.z) * 0.15915494 + 0.5;
                float tanPitch = d.y / max(length(d.xz), 0.0001);

                // Until depth is ready (the first seconds, or no scene permission) nothing is drawn: no older look to fall back on.
                if (_DepthOn < 0.5) return fixed4(0, 0, 0, 0);
                return fixed4(SurfaceLook(_WorldSpaceCameraPos, i.wpos, yaw01, tanPitch, i.pos.xy));
            }
            ENDCG
        }
    }
}
