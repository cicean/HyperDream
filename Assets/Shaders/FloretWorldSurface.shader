// Floret/WorldSurface: every surface of the Dune World (room shell, terrain, rock massifs, sky). Opaque, dithered cut-outs:
//   - where the headset's depth says a real thing is nearer than this surface by more than a margin, the pixel is not drawn,
//     so the real picture (passthrough) shows there: furniture, people, hands and doors are never covered;
//   - the whole world fades with the global opacity (the safety rules) the same way;
//   - wall openings (windows, doors) are rectangles in the wall's own coordinates (uv, metres) and are not drawn.
// _Kind: 0 sand floor, 1 rock wall, 2 rock ceiling, 3 terrain, 4 sky, 5 rock massif.
Shader "Floret/WorldSurface"
{
    Properties
    {
        _Kind ("Kind", Float) = 0
        _Margin ("Cut-out margin (m)", Float) = 0.25
        _Fog ("Fog strength", Float) = 1
        _RockScale ("Rock detail scale", Float) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Geometry+5" "RenderType" = "Opaque" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite On
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha      // soft cut-out edge: the alpha is also what the passthrough underlay shows through

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            #include "Packages/com.meta.xr.sdk.core/Shaders/EnvironmentDepth/BiRP/EnvironmentOcclusionBiRP.cginc"

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 wpos : TEXCOORD0;
                float3 wn : TEXCOORD1;
                float2 uv : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float _Kind, _Margin, _Fog, _RockScale;
            float4 _Open[8];
            float _OpenCount;
            float _DuneWorldOpacity;        // global: 0..1, the safety fade (set by DuneWorld)
            float4 _DuneSunDir;             // global: direction towards the sun
            float _DuneFarDist;             // global: depth range of the headset (m)
            float4 _RoomPoly[16];           // global: the room outline in x, z, two points per entry (set by DuneWorld)
            float _RoomPolyCount;           // global: number of outline points
            float4x4 _FurnInv[8];           // global: world to unit-box space of each furniture volume (grown a little)
            float4 _FurnSize[8];            // global: the grown box size in metres
            float _FurnCount;               // global: number of furniture volumes

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.wpos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.wn = UnityObjectToWorldNormal(v.normal);
                o.uv = v.uv;
                return o;
            }

            float Hash21(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Hash31(float3 p) { return frac(sin(dot(p, float3(127.1, 311.7, 74.7))) * 43758.5453); }
            float VNoise(float3 p)
            {
                float3 i = floor(p), f = frac(p); f = f * f * (3.0 - 2.0 * f);
                float a = lerp(lerp(Hash31(i), Hash31(i + float3(1, 0, 0)), f.x), lerp(Hash31(i + float3(0, 1, 0)), Hash31(i + float3(1, 1, 0)), f.x), f.y);
                float b = lerp(lerp(Hash31(i + float3(0, 0, 1)), Hash31(i + float3(1, 0, 1)), f.x), lerp(Hash31(i + float3(0, 1, 1)), Hash31(i + float3(1, 1, 1)), f.x), f.y);
                return lerp(a, b, f.z);
            }
            float N1(float x) { float i = floor(x); float f = frac(x); f = f * f * (3.0 - 2.0 * f); return lerp(Hash21(float2(i, 3.0)), Hash21(float2(i + 1.0, 3.0)), f); }
            float3 Lin(float3 c) { return pow(c, 2.2); }

            // Dithering threshold in [0, 1) per screen pixel, so partial opacity is a stipple that the 72 Hz eye integrates.
            float Dither(float2 sp) { return frac(52.9829189 * frac(dot(sp, float2(0.06711056, 0.00583715)))); }

            // Rock: horizontal strata bent by noise, with a derivative bump from the same height.
            float RockHeight(float3 p, float vert)
            {
                float s = _RockScale;
                float strata = sin(p.y * 9.0 * s + VNoise(p * 1.1 * s) * 4.0) * 0.5 + 0.5;
                strata = smoothstep(0.25, 0.75, strata);                                   // hard-edged sandstone beds
                float rough = VNoise(p * 3.1 * s) * 0.65 + VNoise(p * 8.7 * s) * 0.35;
                float crack = 1.0 - smoothstep(0.0, 0.05, abs(VNoise(float3(p.x * 2.4, p.y * 0.5, p.z * 2.4) * s) - 0.5));   // vertical fractures
                return saturate(strata * 0.5 + rough * 0.4 - crack * 0.3 * vert + 0.1);
            }

            float3 Panorama(float3 d)
            {
                float az = atan2(d.x, d.z);
                float3 S = normalize(_DuneSunDir.xyz);
                float cs = dot(d, S);
                float3 top = float3(0.58, 0.50, 0.44), hor = float3(0.96, 0.74, 0.48);
                float3 c = lerp(hor, top, smoothstep(0.0, 0.7, d.y));
                c += float3(1.0, 0.72, 0.38) * pow(saturate(cs), 18.0) * 0.6;
                c += float3(1.0, 0.92, 0.75) * smoothstep(0.9985, 0.9994, cs) * 1.8;
                float below = smoothstep(0.0, -0.15, d.y);
                c = lerp(c, float3(0.62, 0.44, 0.28), below);
                return c;
            }

            // Where the ray from the eye leaves the room outline: the point the real walls stand at in that direction. The far
            // surfaces (desert, sky, massifs) are seen through openings in the walls, so they are cut out against the wall,
            // not against their own distance (the real window glass is at the wall).
            float3 ShellPoint(float3 O, float3 target)
            {
                float2 d = target.xz - O.xz;
                float tbest = 1e9;
                int n = (int)_RoomPolyCount;
                for (int k = 0; k < 32; k++)
                {
                    if (k >= n) break;
                    int k2 = (k + 1) % n;
                    float2 a = k % 2 == 0 ? _RoomPoly[k / 2].xy : _RoomPoly[k / 2].zw;
                    float2 b = k2 % 2 == 0 ? _RoomPoly[k2 / 2].xy : _RoomPoly[k2 / 2].zw;
                    float2 e = b - a;
                    float den = d.x * e.y - d.y * e.x;
                    if (abs(den) < 1e-6) continue;
                    float2 ao = a - O.xz;
                    float t = (ao.x * e.y - ao.y * e.x) / den;
                    float u = (ao.x * d.y - ao.y * d.x) / den;
                    if (t > 0.0 && u >= 0.0 && u <= 1.0) tbest = min(tbest, t);
                }
                if (tbest > 1e8) return target;
                return O + (target - O) * min(tbest, 1.0);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                if (_DuneWorldOpacity < 0.003) discard;      // faded out: no depth work at all
                float3 O = _WorldSpaceCameraPos;
                float dist = length(i.wpos - O);

                // --- openings in walls (windows, doors): not drawn, so the desert beyond shows
                if (_Kind > 0.5 && _Kind < 1.5)
                {
                    for (int k = 0; k < 8; k++)
                    {
                        if (k >= (int)_OpenCount) break;
                        float4 r = _Open[k];
                        if (i.uv.x > r.x && i.uv.x < r.z && i.uv.y > r.y && i.uv.y < r.w) discard;
                    }
                }

                // --- the safety fade and the real-thing cut-out, both as dithered not-drawn pixels
                float keep = _DuneWorldOpacity;
                float3 Wc = _Kind > 2.5 ? ShellPoint(O, i.wpos) : i.wpos;
                bool skin = false; float3 skinLocal = 0; float3 skinPoint = 0; int skinIdx = 0;
                float4 D = mul(_EnvironmentDepthReprojectionMatrices[unity_StereoEyeIndex], float4(Wc, 1.0));
                float zv = abs(D.w);
                float2 duv = (D.xy / max(zv, 0.001) + 1.0) * 0.5;
                if (all(duv > 0.0) && all(duv < 1.0))
                {
                    // the nearest of three taps (centre and a diagonal pair): a slightly larger cut-out hides shimmer and keeps edges on the safe side
                    float2 e = _EnvironmentDepthTexture_TexelSize.xy * 2.5;
                    float z0 = SampleEnvironmentDepthLinear(duv);
                    float z1 = SampleEnvironmentDepthLinear(duv + e);
                    float z2 = SampleEnvironmentDepthLinear(duv - e);
                    float zr = 1e3;
                    if (z0 > 0.1) zr = min(zr, z0);
                    if (z1 > 0.1) zr = min(zr, z1);
                    if (z2 > 0.1) zr = min(zr, z2);
                    float cut = smoothstep(_Margin, _Margin + 0.15, zv - zr);          // a real thing clearly in front
                    // is the real surface here a piece of furniture? (its point, along this ray at the real depth, lies inside a scanned box)
                    if (_FurnCount > 0.5 && zr < 6.0)
                    {
                        float3 Pr = O + (Wc - O) * (zr / max(zv, 0.001));
                        for (int f = 0; f < 8; f++)
                        {
                            if (f >= (int)_FurnCount) break;
                            float3 lp = mul(_FurnInv[f], float4(Pr, 1.0)).xyz;
                            float3 a3 = abs(lp);
                            if (max(a3.x, max(a3.y, a3.z)) < 0.5)
                            {
                                skin = true; skinLocal = lp; skinIdx = f; skinPoint = Pr;
                                break;
                            }
                        }
                        if (skin) cut = 0.0;
                    }
                    keep *= 1.0 - cut;
                }
                if (keep < 0.02) discard;
                float alpha = saturate(keep);

                // --- brutalist sandstone skin on scanned furniture: block faces, bedding lines, a chamfer, drifted sand at the foot
                if (skin)
                {
                    float3 al = abs(skinLocal);
                    float3 ax = al.x > al.y ? (al.x > al.z ? float3(1, 0, 0) : float3(0, 0, 1)) : (al.y > al.z ? float3(0, 1, 0) : float3(0, 0, 1));
                    float3 fn = normalize(float3(_FurnInv[skinIdx][0][0], _FurnInv[skinIdx][0][1], _FurnInv[skinIdx][0][2])) * ax.x * sign(skinLocal.x)
                              + normalize(float3(_FurnInv[skinIdx][1][0], _FurnInv[skinIdx][1][1], _FurnInv[skinIdx][1][2])) * ax.y * sign(skinLocal.y)
                              + normalize(float3(_FurnInv[skinIdx][2][0], _FurnInv[skinIdx][2][1], _FurnInv[skinIdx][2][2])) * ax.z * sign(skinLocal.z);
                    float3 Ss = normalize(_DuneSunDir.xyz);
                    float hs = RockHeight(skinPoint * 2.4, 0.2);
                    float grain = VNoise(skinPoint * 38.0) * 0.5 + VNoise(skinPoint * 90.0) * 0.5;
                    float lits = saturate(dot(fn, Ss) * 0.7 + 0.3);
                    float chamfer = smoothstep(0.42, 0.5, max(al.x, max(al.y, al.z)));       // brighter, harder light at the block edge
                    float3 stone = lerp(float3(0.27, 0.22, 0.18), float3(0.60, 0.50, 0.38), saturate(hs * 1.35)) * (0.82 + 0.36 * grain);
                    float3 colS = Lin(stone) * lerp(float3(0.30, 0.27, 0.30), float3(1.35, 1.05, 0.74), lits) * (1.0 + chamfer * 0.35);
                    float yAbove = skinPoint.y - _FurnSize[skinIdx].w;                          // metres above the foot (world height)
                    colS = lerp(Lin(float3(0.80, 0.60, 0.37)) * 1.05, colS, smoothstep(0.02, 0.14, yAbove));
                    float fogS = 1.0 - exp(-length(skinPoint - O) * 0.006 * _Fog);
                    colS = lerp(colS, Lin(float3(0.86, 0.66, 0.44)), saturate(fogS));
                    return fixed4(colS, alpha);
                }

                // --- the surface
                float3 N = normalize(i.wn);
                if (dot(N, O - i.wpos) < 0.0) N = -N;
                float3 S = normalize(_DuneSunDir.xyz);
                float3 col;
                if (_Kind > 3.5 && _Kind < 4.5)
                {
                    col = Lin(Panorama(normalize(i.wpos - O)));
                    return fixed4(col, alpha);
                }
                float3 sand = float3(0.80, 0.60, 0.37), rockLo = float3(0.42, 0.28, 0.17), rockHi = float3(0.80, 0.58, 0.34);
                if (_Kind < 0.5 || (_Kind > 2.5 && _Kind < 3.5))
                {
                    // sand: fine ripples that only catch the low sun
                    float rp = VNoise(float3(i.wpos.x * 5.0, 0.0, i.wpos.z * 5.0)) * 0.5 + VNoise(float3(i.wpos.x * 17.0, 0.0, i.wpos.z * 17.0)) * 0.25;
                    float3 Np = normalize(N + float3(ddx(rp), 0.0, ddy(rp)) * 0.0 + float3(cos(rp * 20.0) * 0.12, 0.0, sin(rp * 22.0) * 0.12));
                    float ndl = dot(Np, S);
                    float lit = saturate(ndl * 0.65 + 0.35);
                    col = Lin(sand) * lerp(float3(0.30, 0.27, 0.30), float3(1.35, 1.05, 0.72), lit) * (0.88 + 0.24 * rp);
                }
                else
                {
                    float h = RockHeight(i.wpos, 1.0 - abs(N.y));
                    float3 dpx = ddx(i.wpos), dpy = ddy(i.wpos);
                    float hx = ddx(h), hy = ddy(h);           // one height evaluation: the bump from screen-space derivatives
                    float3 Nb = normalize(N - (cross(dpy, N) * hx + cross(N, dpx) * hy) * 6.0);
                    float ndl = dot(Nb, S);
                    float lit = saturate(ndl * 0.7 + 0.3);
                    float3 albedo = lerp(Lin(rockLo), Lin(rockHi), saturate(h * 1.1));
                    col = albedo * lerp(float3(0.28, 0.26, 0.30), float3(1.40, 1.08, 0.74), lit);
                    // corner darkening: where the wall meets floor and ceiling (uv.y is the height above the floor in metres)
                    if (_Kind > 0.5 && _Kind < 1.5) col *= lerp(0.55, 1.0, smoothstep(0.0, 0.7, i.uv.y));
                }
                // fog towards the haze colour
                float fog = 1.0 - exp(-dist * 0.006 * _Fog);
                col = lerp(col, Lin(float3(0.86, 0.66, 0.44)), saturate(fog));
                return fixed4(col, alpha);
            }
            ENDCG
        }
    }
}
