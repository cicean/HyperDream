Shader "Floret/DuneSietch"
{
    // The Dune (Arrakis) overlay, drawn over the ochre-graded system passthrough, on an inside-out sphere around the head
    // (position follows the head, rotation does not, so everything is fixed to the room's directions).
    //  1. Haze: a warm veil that grows with distance. Vignette and film grain, head-locked.
    //  2. Carved sietch surfaces (needs depth): ceilings are coffered grids of recessed panels, walls carry carved panels
    //     with rows of wedge glyphs. Relief is shaded against one fixed light direction, so every edge has a lit lip and a
    //     dark side. Carved, not glowing: the layer darkens or adds a faint cream edge, it never adds light on its own.
    //     Lamp pools: the real picture's brightness (blurred) drives how strongly the carving shows, with a hard falloff.
    //  3. Dust: a sparse set of slow fine motes in the air, indoors.
    //  4. Wind sand: only where depth shows nothing within range (windows, doors, far distance): stretched grains travelling
    //     along one world-fixed wind direction on three shells at different distances, plus a drifting warm haze curtain.
    // Output is premultiplied alpha, so the compositor shows it over the passthrough layer.
    Properties
    {
        _Reveal ("Entering effect 0..1", Range(0, 1)) = 1
        _FarDist ("Depth range (m)", Float) = 4.5
        _PanelSize ("Panel width (m)", Range(0.3, 1.5)) = 0.7
        _Relief ("Relief strength", Range(0, 3)) = 1.2
        _CarveGain ("Carving opacity", Range(0, 2)) = 1
        _LampGain ("Lamp falloff power", Range(1, 4)) = 2.2
        _GridYaw ("Panel grid rotation (degrees)", Range(0, 90)) = 0
        _WeakCut ("Depth roughness where carving is gone", Range(0.01, 0.2)) = 0.06
        _EdgeStep ("Depth tap distance", Range(0.005, 0.05)) = 0.015
        _Haze ("Haze strength", Range(0, 1.5)) = 0.5
        _Grain ("Film grain", Range(0, 0.2)) = 0.05
        _Vignette ("Dark corners", Range(0, 1.5)) = 0.4
        _SandDensity ("Share of sand cells", Range(0, 1)) = 0.55
        _WindSpeed ("Wind speed multiplier", Range(0, 3)) = 1
        _DustDensity ("Share of dust cells", Range(0, 0.6)) = 0.12
        _SunGain ("Sun light strength", Range(0, 2)) = 1
        _ShadeFloor ("Share of the real brightness kept in shade", Range(0.3, 1)) = 0.55
        _Shadow ("Shadow strength", Range(0, 1)) = 0.8
        _SandFloor ("Floor as sand", Range(0, 1.5)) = 1
        _Rim ("Rim light on near objects", Range(0, 2)) = 1
        _Sky ("Arrakis sky", Range(0, 1)) = 0.75
        _Walk ("Walking mode 0..1 (set by DuneSietch)", Range(0, 1)) = 0
        _SceneTex ("Camera image (set by DuneSietch)", 2D) = "black" {}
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

            float _Reveal, _FarDist, _PanelSize, _Relief, _CarveGain, _LampGain, _GridYaw, _WeakCut, _EdgeStep;
            float _Haze, _Grain, _Vignette, _SandDensity, _WindSpeed, _DustDensity;
            float _SunGain, _ShadeFloor, _Shadow, _SandFloor, _Rim, _Sky, _Walk;
            float4 _SunDir;             // world direction towards the sun (x, y, z), unit length (set by DuneSietch)
            float _DepthOn;             // 1 when the headset's depth is available (set by DuneSietch)
            float4 _WindDir;            // world wind direction (x, 0, z), unit length (set by DuneSietch)

            sampler2D _SceneTex;
            float4x4 _CamRot;           // world direction -> camera direction (inverse of the capture rotation)
            float4 _CamA;               // picture position = (a + b * x/z, c + d * y/z)
            float _SceneOn;
            float _FloretExposure;      // global, set by AutoExposure

            static const float PIXELS_PER_RAD = 1146.0;     // about 20 px per degree on a Quest 3

            float Hash11(float n) { return frac(sin(n * 127.1) * 43758.5453); }
            float Hash21(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Hash31(float3 p) { return frac(sin(dot(p, float3(127.1, 311.7, 74.7))) * 43758.5453); }

            // Colours are written as display values; the project renders in linear space.
            float3 Lin(float3 c) { return pow(c, 2.2); }

            // Premultiplied "src over dst".
            float4 Over(float4 src, float4 dst) { return src + dst * (1.0 - src.a); }

            float3 ScenePoint(float3 d)
            {
                if (_SceneOn < 0.5) return float3(0.0, 0.0, 0.0);
                float3 dc = mul((float3x3)_CamRot, d);
                if (dc.z < 0.1) return float3(0.0, 0.0, 0.0);
                float2 vp = float2(_CamA.x + _CamA.y * dc.x / dc.z, _CamA.z + _CamA.w * dc.y / dc.z);
                float edge = min(min(vp.x, 1.0 - vp.x), min(vp.y, 1.0 - vp.y));
                if (edge <= 0.0) return float3(0.0, 0.0, 0.0);
                return float3(vp, saturate(edge / 0.08));
            }

            // Brightness of the real picture in a direction: (value 0..1, weight). Blurred with a few wide taps: lamps are
            // pools, not pixels.
            float2 SceneBrightness(float3 d)
            {
                float3 sp = ScenePoint(d);
                if (sp.z <= 0.0) return float2(0.0, 0.0);
                float e = 0.03;
                float l = 0.0;
                l += dot(tex2Dlod(_SceneTex, float4(sp.xy, 0, 3)).rgb, float3(0.299, 0.587, 0.114)) * 0.4;
                l += dot(tex2Dlod(_SceneTex, float4(sp.xy + float2(e, 0), 0, 3)).rgb, float3(0.299, 0.587, 0.114)) * 0.15;
                l += dot(tex2Dlod(_SceneTex, float4(sp.xy - float2(e, 0), 0, 3)).rgb, float3(0.299, 0.587, 0.114)) * 0.15;
                l += dot(tex2Dlod(_SceneTex, float4(sp.xy + float2(0, e), 0, 3)).rgb, float3(0.299, 0.587, 0.114)) * 0.15;
                l += dot(tex2Dlod(_SceneTex, float4(sp.xy - float2(0, e), 0, 3)).rgb, float3(0.299, 0.587, 0.114)) * 0.15;
                float ex = _FloretExposure > 0.0 ? _FloretExposure : 1.0;
                return float2(saturate(l * ex), sp.z);
            }

            // ---------------------------------------------------------------------------------------------------------
            // Depth (own copy of the helpers the Matrix surface look uses; Matrix is not touched)
            // ---------------------------------------------------------------------------------------------------------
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

            // Surface point on the eye ray through world point W. Returns the depth along the depth camera's axis
            // (_FarDist when nothing valid is within range).
            float SurfaceAt(float3 O, float3 W, bool smoothDepth, out float3 P)
            {
                float4 D = mul(_EnvironmentDepthReprojectionMatrices[unity_StereoEyeIndex], float4(W, 1.0));
                float dw = max(abs(D.w), 0.001);
                float2 duv = (D.xy / D.w + 1.0) * 0.5;
                float z = smoothDepth ? DepthAt(duv) : min(SampleEnvironmentDepthLinear(duv), _FarDist);
                // A thin ring with no value around objects reads as far: fill it from the farthest valid neighbour, so a single
                // missing texel indoors is not mistaken for a window. A wide hole (a real window) stays far.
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

            // ---------------------------------------------------------------------------------------------------------
            // Carved panels
            // ---------------------------------------------------------------------------------------------------------

            // Signed distance to a box (negative inside), box half size h, centred.
            float SdBox(float2 p, float2 h)
            {
                float2 q = abs(p) - h;
                return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0);
            }

            // One glyph in a cell (uv 0..1): a few wedge and bar strokes chosen by hash. Returns 0..1.
            float Glyph(float seed, float2 uv)
            {
                float h = Hash11(seed);
                float b0 = step(0.0, frac(h * 7.0) - 0.45);                // vertical bar
                float b1 = step(0.0, frac(h * 13.0 + 0.3) - 0.62);         // horizontal bar
                float b2 = step(0.0, frac(h * 5.0 + 0.6) - 0.5);           // wedge, point up
                float b3 = step(0.0, frac(h * 11.0 + 0.1) - 0.7);          // wedge, point right
                if (b0 + b1 + b2 + b3 < 0.5) b2 = 1.0;
                float2 p = uv - 0.5;
                float vbar = b0 * step(abs(p.x), 0.07) * step(abs(p.y), 0.36);
                float hbar = b1 * step(abs(p.y), 0.07) * step(abs(p.x), 0.36);
                float wu = b2 * step(abs(p.x), (0.40 - p.y) * 0.45) * step(-0.05, p.y) * step(p.y, 0.40);
                float wr = b3 * step(abs(p.y), (0.40 - p.x) * 0.45) * step(-0.05, p.x) * step(p.x, 0.40);
                return saturate(vbar + hbar + wu + wr);
            }

            // Height field of one panel cell (cu 0..1 across the panel, aspect = width / height of the panel in metres).
            // 1 = the original face of the stone, lower = recessed. Glyph lines are cut deeper still.
            float Panel(float2 cu, float aspect, float cellId, float glyphFade)
            {
                float2 p = (cu - 0.5) * float2(aspect, 1.0);
                float2 half = float2(aspect, 1.0) * 0.5;
                float sd = SdBox(p, half - 0.06);                      // negative inside the recess
                float inside = smoothstep(0.0, 0.025, -sd);            // 0 at the rim, 1 in the recess
                float step2 = smoothstep(0.06, 0.09, -sd);             // a second, deeper step
                float h = 1.0 - 0.45 * inside - 0.25 * step2;
                // Rows of glyphs on the deeper floor (about 4 cm cells).
                float cols = max(3.0, floor(aspect * _PanelSize / 0.04));
                float rows = 4.0;
                float2 gp = float2(cu.x, (cu.y - 0.18) / 0.64);
                if (gp.y > 0.0 && gp.y < 1.0 && -sd > 0.14)
                {
                    float2 gc = float2(gp.x * cols, gp.y * rows);
                    float2 gid = floor(gc);
                    float gl = Glyph(cellId * 17.0 + gid.x * 3.1 + gid.y * 29.7, frac(gc));
                    // Some cells are left empty, like worn stone.
                    gl *= step(0.2, Hash21(gid + cellId));
                    h -= 0.22 * gl * glyphFade * inside;
                }
                return h;
            }

            // Carved surface: returns premultiplied colour and alpha. P surface point, N normal facing the wearer.
            float4 Carve(float3 P, float3 N, float3 d, float dist, float lamp, float ndv)
            {
                float4 outc = float4(0.0, 0.0, 0.0, 0.0);
                float cw = _PanelSize;
                const float AZ = 0.2617994;                              // 15 degrees
                float gy = radians(_GridYaw);
                float2 tu, tv;
                float ch, aspect;
                float2 cuv;
                float cellKind;
                if (abs(N.y) > 0.6)
                {
                    // Ceiling (or floor): square coffers on a world grid; floors are left plain.
                    if (N.y > 0.0) return outc;
                    float cs = cos(gy), sn = sin(gy);
                    float2 q = float2(cs * P.x - sn * P.z, sn * P.x + cs * P.z) / cw;
                    cuv = q;
                    aspect = 1.0;
                    tu = float2(cs, sn);
                    tv = float2(-sn, cs);
                    cellKind = 1.0;
                }
                else
                {
                    // Wall: panels 0.45 m wide by 0.7 m tall, rows of them; the wall direction snapped to 15 degree steps.
                    float az = atan2(N.x, N.z) + gy;
                    float azq = round(az / AZ);
                    float2 tg = float2(cos(azq * AZ), -sin(azq * AZ));
                    float pw = cw * 0.64;
                    cuv = float2(dot(P.xz, tg) / pw, P.y / cw);
                    aspect = pw / cw;
                    tu = tg;
                    tv = float2(0.0, 0.0);
                    cellKind = 2.0;
                }
                float2 cid = floor(cuv);
                float2 cu = frac(cuv);
                float cellId = Hash21(cid + cellKind * 31.0);
                // Wall: a plain lintel band every fourth row.
                if (cellKind > 1.5 && fmod(cid.y + 4000.0, 4.0) < 0.5) return outc;

                float pxPanel = PIXELS_PER_RAD * cw / max(dist, 0.3) * max(ndv, 0.25);
                float glyphFade = smoothstep(1.5, 4.0, pxPanel / 17.0);
                float panelFade = smoothstep(4.0, 12.0, pxPanel);
                if (panelFade <= 0.001) return outc;

                // Height and its slope across the cell (forward differences, about one pixel).
                float e = clamp(1.4 / max(pxPanel, 1.0), 0.004, 0.05);
                float h0 = Panel(cu, aspect, cellId, glyphFade);
                float hx = Panel(cu + float2(e, 0.0), aspect, cellId, glyphFade);
                float hy = Panel(cu + float2(0.0, e), aspect, cellId, glyphFade);
                float2 grad = float2(hx - h0, hy - h0) / e;

                // Light direction in the surface's own axes: fixed in the world, from above and to one side.
                const float3 L = float3(-0.45, 0.8, 0.35);
                float3 Lw = normalize(L);
                float3 Tu, Tv;
                if (cellKind < 1.5) { Tu = float3(tu.x, 0.0, tu.y); Tv = float3(tv.x, 0.0, tv.y); }
                else { Tu = float3(tu.x, 0.0, tu.y); Tv = float3(0.0, 1.0, 0.0); }
                float2 Ls = float2(dot(Lw, Tu), dot(Lw, Tv));
                // A recess edge that faces the light is lit, the opposite one is in shadow (slope against the light).
                float shade = clamp(-dot(grad, Ls) * 0.12 * _Relief, -1.0, 1.0);

                float recess = saturate((1.0 - h0) * 1.6);                // 0 on the stone face, 1 deep in the cut
                float3 dark = Lin(float3(0.07, 0.04, 0.02));
                float3 lit = Lin(float3(1.0, 0.86, 0.58));
                float ad = (saturate(-shade) * 0.55 + recess * 0.18) * _CarveGain;
                float al = saturate(shade) * 0.40 * _CarveGain * lamp;
                float a = saturate(ad + al * 0.5);
                outc = float4(dark * ad + lit * al, a);
                return outc * panelFade;
            }

            // ---------------------------------------------------------------------------------------------------------
            // Air: dust indoors, wind sand outside
            // ---------------------------------------------------------------------------------------------------------

            // Sparse fine motes: a few slices through the room up to the distance of the surface, each a hashed 3D grid.
            float Dust(float3 O, float3 d, float dist)
            {
                float acc = 0.0;
                for (int k = 0; k < 3; k++)
                {
                    float r = 0.7 + k * 0.9;
                    if (r > dist) break;
                    float3 Q = O + d * r;
                    Q += float3(_Time.y * 0.015, -_Time.y * 0.03, _Time.y * 0.01);
                    float cs = 0.4;
                    float3 id = floor(Q / cs);
                    if (Hash31(id + k * 17.0) > _DustDensity) continue;
                    float3 c = (id + float3(Hash31(id + 3.1), Hash31(id + 7.7), Hash31(id + 11.3))) * cs;
                    float rad = 0.006 + 0.0009 * r * 2.0;
                    float dd = length(Q - c) / rad;
                    acc += (1.0 - smoothstep(0.3, 1.0, dd)) * (0.4 + 0.6 * Hash31(id + 5.5));
                }
                return acc;
            }

            float VNoise(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float n000 = Hash31(i), n100 = Hash31(i + float3(1, 0, 0)), n010 = Hash31(i + float3(0, 1, 0)), n110 = Hash31(i + float3(1, 1, 0));
                float n001 = Hash31(i + float3(0, 0, 1)), n101 = Hash31(i + float3(1, 0, 1)), n011 = Hash31(i + float3(0, 1, 1)), n111 = Hash31(i + float3(1, 1, 1));
                return lerp(lerp(lerp(n000, n100, f.x), lerp(n010, n110, f.x), f.y), lerp(lerp(n001, n101, f.x), lerp(n011, n111, f.x), f.y), f.z);
            }

            // Wind sand: three shells (near, middle, far). Grains travel along the world wind direction; each one is a streak
            // stretched along the wind, long and bright on the near shell, fine and faint on the far one.
            float4 Sand(float3 O, float3 d)
            {
                float3 w = normalize(_WindDir.xyz + 1e-5);
                float acc = 0.0;
                for (int k = 0; k < 3; k++)
                {
                    float R = k == 0 ? 5.0 : (k == 1 ? 14.0 : 40.0);
                    float cs = k == 0 ? 0.5 : (k == 1 ? 1.2 : 3.5);
                    float spd = (k == 0 ? 4.0 : (k == 1 ? 8.0 : 16.0)) * _WindSpeed;
                    float3 S = O + d * R;
                    S -= w * (_Time.y * spd);
                    float3 id = floor(S / cs);
                    if (Hash31(id + k * 19.0) > _SandDensity) continue;
                    float3 c = (id + float3(Hash31(id + 3.1), Hash31(id + 7.7), Hash31(id + 11.3))) * cs;
                    float3 rel = S - c;
                    float along = dot(rel, w);
                    float3 perp = rel - along * w;
                    float len = cs * (0.5 + 0.8 * Hash31(id + 1.3));
                    float thick = max(0.025 * cs, R * 0.0012);
                    float m = exp(-(along * along) / (len * len)) * exp(-dot(perp, perp) / (thick * thick));
                    acc += m * (0.35 + 0.65 * Hash31(id + 9.9)) * (k == 0 ? 1.0 : (k == 1 ? 0.7 : 0.5));
                }
                // A drifting warm curtain: slow low-frequency noise carried by the wind.
                float3 H = O + d * 18.0 - w * (_Time.y * 2.5 * _WindSpeed);
                float curtain = VNoise(H * 0.12) * 0.7 + VNoise(H * 0.31) * 0.3;
                return float4(acc, curtain, 0.0, 0.0);
            }


            // ---------------------------------------------------------------------------------------------------------
            // Relight: one low warm sun, shadows from depth, sand floor, rim light, Arrakis sky
            // ---------------------------------------------------------------------------------------------------------
            float N1(float x) { float i = floor(x); float f = frac(x); f = f * f * (3.0 - 2.0 * f); return lerp(Hash11(i), Hash11(i + 1.0), f); }

            // Share of the sun that does not reach P: march towards the sun through the depth image; a tap whose ray point lies
            // behind a nearer surface (within a thickness band) is in shadow.
            float SunShadow(float3 P, float3 L, float jitter)
            {
                float occ = 0.0;
                [unroll] for (int k = 0; k < 4; k++)
                {
                    float h = (k + 0.5 + jitter) / 4.0 * 1.5;
                    float3 Q = P + L * h;
                    float4 D = mul(_EnvironmentDepthReprojectionMatrices[unity_StereoEyeIndex], float4(Q, 1.0));
                    float qd = abs(D.w);
                    float2 uv = (D.xy / max(qd, 0.001) + 1.0) * 0.5;
                    if (any(uv < 0.0) || any(uv > 1.0)) continue;
                    float zs = min(SampleEnvironmentDepthLinear(uv), _FarDist);
                    float behind = qd - zs;                                     // positive: the ray point is behind a surface
                    occ = max(occ, smoothstep(0.05, 0.12, behind) * (1.0 - smoothstep(0.5, 0.9, behind)) * (1.0 - h / 2.4));
                }
                return occ;
            }

            // The Arrakis panorama in a world direction (display values, as a premultiplied colour is built by the caller).
            float3 Panorama(float3 d)
            {
                float az = atan2(d.x, d.z);
                float3 S = normalize(_SunDir.xyz);
                float cs = dot(d, S);
                float3 top = float3(0.60, 0.52, 0.45), hor = float3(0.96, 0.74, 0.48);
                float3 c = lerp(hor, top, smoothstep(0.0, 0.7, d.y));
                c += float3(1.0, 0.72, 0.38) * pow(saturate(cs), 18.0) * 0.55;        // the sun's halo in the dust
                c += float3(1.0, 0.9, 0.7) * smoothstep(0.9985, 0.9994, cs) * 1.6;    // the disc
                float ridgeA = 0.035 + 0.05 * N1(az * 2.5) + 0.02 * N1(az * 9.0);     // far dunes
                float ridgeB = 0.015 + 0.04 * N1(az * 3.5 + 11.0) + 0.012 * N1(az * 14.0);   // near dunes
                float massif = 0.30 * exp(-pow((az - 2.2) / 0.32, 2.0)) * (0.7 + 0.6 * N1(az * 30.0)) + 0.16 * exp(-pow((az + 0.9) / 0.5, 2.0)) * (0.8 + 0.4 * N1(az * 22.0));
                float3 rock = lerp(float3(0.30, 0.21, 0.15), float3(0.62, 0.42, 0.26), saturate(dot(normalize(float3(d.x, 0.3, d.z)), S) * 0.5 + 0.5));
                c = lerp(c, lerp(rock, hor, 0.45), smoothstep(massif + 0.004, massif - 0.004, d.y) * step(0.0, massif - 0.01));
                c = lerp(c, lerp(float3(0.62, 0.44, 0.28), hor, 0.5), smoothstep(ridgeA + 0.004, ridgeA - 0.004, d.y));
                c = lerp(c, float3(0.46, 0.31, 0.19) + 0.2 * saturate(dot(S.xz, normalize(d.xz + 1e-4))) * float3(0.8, 0.5, 0.25), smoothstep(ridgeB + 0.004, ridgeB - 0.004, d.y));
                return c;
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

            fixed4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 centre = float3(unity_ObjectToWorld._m03, unity_ObjectToWorld._m13, unity_ObjectToWorld._m23);
                float3 O = _WorldSpaceCameraPos;
                float3 W = i.wpos;
                float3 d = normalize(W - centre);
                float2 suv = i.pos.xy / _ScreenParams.xy;                // head-locked, for the film layer

                float rv = smoothstep(0.0, 0.4, _Reveal);               // haze and sand come in first
                float dist = _FarDist;
                float outside = 0.0;
                float4 col = float4(0.0, 0.0, 0.0, 0.0);

                if (_DepthOn > 0.5)
                {
                    float3 P;
                    float z = SurfaceAt(O, W, true, P);
                    dist = length(P - O);
                    bool hit = z < _FarDist - 0.08;

                    // Normal and roughness from four neighbouring depth taps.
                    float3 dd = normalize(W - O);
                    float3 T1 = normalize(cross(float3(0.0, 1.0, 0.0), dd));
                    float3 T2 = cross(dd, T1);
                    float s = _EdgeStep * length(W - O);
                    float3 Pa, Pb, Pc, Pd;
                    float za = SurfaceAt(O, W + T1 * s, false, Pa);
                    float zb = SurfaceAt(O, W - T1 * s, false, Pb);
                    float zc = SurfaceAt(O, W + T2 * s, false, Pc);
                    float zd = SurfaceAt(O, W - T2 * s, false, Pd);

                    if (hit)
                    {
                        float3 N = cross(Pa - Pb, Pc - Pd);
                        N = dot(N, N) > 1e-10 ? normalize(N) : -dd;
                        if (dot(N, dd) > 0.0) N = -N;
                        float r = max(abs((za - z) - (z - zb)), abs((zc - z) - (z - zd))) / max(z, 0.2);
                        float plane = 1.0 - smoothstep(_WeakCut * 0.5, _WeakCut * 1.3, r);      // clutter and people: no carving
                        float ndv = saturate(abs(dot(N, dd)));
                        float graze = smoothstep(0.15, 0.4, ndv);
                        float range = 1.0 - smoothstep(2.5, _FarDist, dist);
                        // The carving comes in from the nearest surfaces outwards while entering.
                        float vis = saturate((_Reveal - 0.25) * 2.0 - dist / _FarDist * 0.8);

                        float2 sb = SceneBrightness(dd);
                        float lampBase = sb.y > 0.0 ? lerp(0.5, sb.x, sb.y) : 0.5;     // flat gain outside the camera's view
                        float flick = 1.0 + 0.06 * sin(_Time.y * 2.5 + Hash21(floor(P.xz * 0.5)) * 6.28);
                        float lamp = pow(saturate(lampBase * 2.0), _LampGain) * flick;
                        float4 carve = Carve(P, N, dd, dist, lamp, ndv);
                        float strength = plane * graze * range * vis * lerp(0.35, 1.0, saturate(lamp)) * (1.0 - 0.6 * _Walk);
                        col = Over(carve * strength, col);

                        // --- Relight: the real picture stays; a fixed low sun adds gold on its side and brown on the other.
                        float3 Ls = normalize(_SunDir.xyz);
                        bool floorish = N.y > 0.8 && P.y < O.y - 0.8;
                        float3 Nl = N;
                        if (floorish)
                        {
                            // fine ripples along the wind, only to catch the low sun
                            float2 wd = normalize(_WindDir.xz + 1e-4);
                            float rp = dot(P.xz, float2(-wd.y, wd.x)) * 16.0 + N1(dot(P.xz, wd) * 6.0) * 5.0;
                            Nl = normalize(N + float3(wd.x, 0.0, wd.y) * cos(rp) * 0.22 * _SandFloor);
                        }
                        float ndl = dot(Nl, Ls);
                        float wrap = saturate(ndl * 0.5 + 0.5);
                        float shadow = _Shadow * SunShadow(P, Ls, Hash21(suv * _ScreenParams.xy)) * saturate(ndl * 3.0 + 1.0);
                        float shadeA = min((1.0 - wrap) * 0.55 + shadow * 0.4, 1.0 - _ShadeFloor);
                        float3 shadeC = Lin(float3(0.10, 0.06, 0.03));
                        float litAmt = saturate(ndl) * (1.0 - shadow) * _SunGain;
                        float3 litC = Lin(float3(0.95, 0.62, 0.26)) * litAmt * 0.20;
                        float rl = smoothstep(0.0, 0.5, _Reveal);
                        col = Over(float4(litC * rl, 0.0), col);
                        col = Over(float4(shadeC * shadeA * rl, shadeA * rl), col);

                        // --- Floor as sand, with its edges (steps, curbs, floor changes) outlined so the way stays readable.
                        if (floorish)
                        {
                            float sa = 0.20 * _SandFloor * rl;
                            col = Over(float4(Lin(float3(0.82, 0.62, 0.36)) * sa, sa), col);
                        }
                        if (P.y < O.y - 0.15 && N.y > 0.5)
                        {
                            float stepEdge = smoothstep(0.08, 0.22, r) * (1.0 - smoothstep(2.5, 3.5, dist));
                            col = Over(float4(Lin(float3(1.0, 0.86, 0.58)) * stepEdge * 0.30 * rl, 0.0), col);
                        }

                        // --- Rim light on near objects that are not flat: a warm outline, whatever the walking state.
                        float nearK = 1.0 - smoothstep(3.0, 4.0, dist);
                        float edgeMag = max(max(abs(za - z), abs(zb - z)), max(abs(zc - z), abs(zd - z))) / max(z, 0.3);
                        float rim = (smoothstep(0.14, 0.34, edgeMag) * 0.8 + pow(1.0 - ndv, 4.0) * 0.25 * (1.0 - plane)) * nearK * _Rim * rl;
                        col = Over(float4(Lin(float3(1.0, 0.72, 0.36)) * rim * 0.28, 0.0), col);
                    }
                    else
                    {
                        // Outside: nothing valid within range. The gate looks at a wider ring so a single bad texel does not
                        // open a hole, and at the real picture's brightness (a dark glossy thing is not a window).
                        float far0 = smoothstep(_FarDist - 0.6, _FarDist - 0.1, z);
                        float s2 = _EdgeStep * 4.0 * length(W - O);
                        float3 Px;
                        float fa = smoothstep(_FarDist - 0.6, _FarDist - 0.1, SurfaceAt(O, W + T1 * s2, false, Px));
                        float fb = smoothstep(_FarDist - 0.6, _FarDist - 0.1, SurfaceAt(O, W - T1 * s2, false, Px));
                        float fc = smoothstep(_FarDist - 0.6, _FarDist - 0.1, SurfaceAt(O, W + T2 * s2, false, Px));
                        float fd = smoothstep(_FarDist - 0.6, _FarDist - 0.1, SurfaceAt(O, W - T2 * s2, false, Px));
                        outside = far0 * fa * fb * fc * fd;
                        float2 sb = SceneBrightness(dd);
                        float bright = sb.y > 0.0 ? lerp(1.0, smoothstep(0.02, 0.22, sb.x), sb.y) : 1.0;
                        outside *= bright;
                        // Sky: above the horizon only; below it nothing is replaced (roads, cars, buildings keep their picture).
                        float skyGate = outside * smoothstep(0.02, 0.10, d.y) * _Sky * smoothstep(0.0, 0.6, _Reveal);
                        if (skyGate > 0.001)
                        {
                            float3 pano = Lin(Panorama(d));
                            float skyA = skyGate * 0.7;                                   // 30 % of the real picture's detail stays
                            col = Over(float4(pano * skyA, skyA), col);
                        }
                    }

                    // Dust: always, up to the surface (or the end of the range).
                    float dust = Dust(O, dd, hit ? dist : _FarDist);
                    float3 dustCol = Lin(float3(0.95, 0.82, 0.58));
                    col = Over(float4(dustCol * dust * 0.5, dust * 0.5) * rv, col);
                }

                // Outside: sand streaks and the drifting haze curtain.
                if (outside > 0.001)
                {
                    float4 sd = Sand(O, d);
                    float3 sandCol = Lin(float3(0.96, 0.84, 0.60));
                    float3 curtCol = Lin(float3(0.78, 0.60, 0.38));
                    float curtain = smoothstep(0.35, 0.8, sd.y) * 0.22;
                    float4 sandL = float4(sandCol * saturate(sd.x) * 0.7, saturate(sd.x) * 0.55);
                    float4 curtL = float4(curtCol * curtain, curtain);
                    col = Over((sandL + curtL * (1.0 - sandL.a)) * outside * rv * (1.0 - 0.6 * _Walk), col);
                }

                // Haze: a warm veil that grows with distance (outside is as far as it gets).
                float hz = _Haze * (1.0 - exp(-lerp(dist, 12.0, outside) * 0.14)) * 0.32 * rv;
                float4 haze = float4(Lin(float3(0.74, 0.56, 0.34)) * hz, hz);
                col = Over(col, haze);

                // Film, head-locked: vignette and grain.
                float2 vc = suv - 0.5;
                float vig = smoothstep(0.35, 0.85, length(vc * float2(1.0, 1.15))) * _Vignette * 0.6;
                float4 vigL = float4(Lin(float3(0.05, 0.03, 0.02)) * vig, vig);
                col = Over(vigL, col);
                float g = Hash21(suv * _ScreenParams.xy + frac(_Time.y * 3.0) * 71.0) * 2.0 - 1.0;
                float ga = abs(g) * _Grain;
                float4 grainL = g > 0.0 ? float4(Lin(float3(1.0, 0.9, 0.7)) * ga, ga) : float4(Lin(float3(0.05, 0.03, 0.02)) * ga, ga);
                col = Over(grainL, col);

                return fixed4(col);
            }
            ENDCG
        }
    }
}
