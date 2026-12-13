Shader "HyperDream/MinecraftWorld"
{
    // Real 3D Minecraft world for the whole view. An inside-out sphere around the head gives each pixel's eye ray; the
    // headset's environment depth places the surface point on that ray; the point is snapped to a world-fixed voxel
    // grid and the cube the ray really enters is drawn: its true front face (top, front or side as seen from here),
    // with correct perspective. Colour comes from the camera picture projected from the camera's own position,
    // snapped towards a Minecraft-like palette; light in steps; face shading like the game.
    Properties
    {
        _SceneTex ("Camera image (set by MinecraftWorld)", 2D) = "black" {}
        _Voxel ("Cube size in metres", Float) = 0.06
        _FarDist ("Distance used where depth is missing or far (m)", Float) = 4.5
        _LightSteps ("Light steps", Float) = 6
        _LightFloor ("Darkest light level", Range(0, 0.6)) = 0.2
        _Keep ("Share of the original colour kept", Range(0, 1)) = 0.93
        _Saturation ("Saturation boost before palette", Float) = 1.0
        _Gain ("Exposure gain (times auto exposure)", Float) = 1.0
        _Gamma ("Shadow lift (lower = brighter shadows)", Float) = 0.85
        _LiveMargin ("Live cubes only where nearer than the room by this (m)", Float) = 0.2
        _LiveMarginPerM ("Extra margin per metre of distance (depth noise and block snapping grow with range)", Float) = 0.1
        _Reveal ("Entering effect 0..1", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Transparent+10" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        ZWrite Off
        // Depth test against the scanned-room blocks (HyperDream/MinecraftRoom writes depth); the fragment's depth is that
        // of its cube pushed back by _LiveMargin, so live depth that agrees with the room stays hidden behind it.
        ZTest LEqual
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
            #include "HyperDreamMinecraftCommon.cginc"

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

            float _Voxel, _FarDist, _LightSteps, _LightFloor, _Keep, _Reveal, _LiveMargin, _LiveMarginPerM;
            float _DepthOn, _RoomOn;   // _RoomOn: the room layer is drawn (set by MinecraftWorld)
            float4 _PersonMin[4], _PersonMax[4];   // world-space boxes around detected people
            float _PersonCount, _PersonVoxel;
            float4x4 _WorldToGrid, _GridToWorld;   // the room's block grid (identity without a room scan)

            // 15 palette colours scaled so the brightest channel is 1: the palette decides hue, light decides brightness.
            // 0 grass, 1 leaves, 2 dirt, 3 planks, 4 sand, 5 stone/grey, 6 clay, 7 water, 8 red, 9 yellow, 10 orange,
            // 11 purple, 12 cyan, 13 pink, 14 dark planks.
            static const float3 PAL[15] = {
                float3(0.71, 1.00, 0.31), float3(0.40, 1.00, 0.30), float3(1.00, 0.73, 0.51), float3(1.00, 0.81, 0.47),
                float3(1.00, 0.93, 0.67), float3(1.00, 1.00, 1.00), float3(0.89, 0.92, 1.00), float3(0.29, 0.41, 1.00),
                float3(1.00, 0.29, 0.26), float3(1.00, 0.89, 0.22), float3(1.00, 0.59, 0.18), float3(0.71, 0.36, 1.00),
                float3(0.23, 0.92, 1.00), float3(1.00, 0.61, 0.72), float3(1.00, 0.67, 0.33)
            };

            float Hash21(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            // Depth with the edge errors removed: point-filtered texture (set by MinecraftWorld), five taps in a cross, the
            // nearest and the farthest dropped and the rest averaged, so flying pixels and one-texel flicker vanish.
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

            fixed4 frag(v2f i, out float outDepth : SV_Depth) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 O = _WorldSpaceCameraPos;
                float3 W = i.wpos;
                float3 d = normalize(W - O);

                // Surface point on this eye ray from the environment depth.
                float4 D = mul(_EnvironmentDepthReprojectionMatrices[unity_StereoEyeIndex], float4(W, 1.0));
                float dw = max(abs(D.w), 0.001);
                float z = _FarDist;
                if (_DepthOn > 0.5)
                {
                    float2 duv = (D.xy / D.w + 1.0) * 0.5;
                    // Outside the depth frame (narrower than the display, and lagging while the head turns) the sampler
                    // would smear its edge into a rectangle of near cubes: leave it to the room layer, or use the far wall.
                    bool inside = D.w > 0.0 && all(duv > 0.01) && all(duv < 0.99);
                    if (!inside && _RoomOn > 0.5) discard;
                    if (inside) z = clamp(DepthAt(duv), 0.2, _FarDist);
                }
                float3 Pw = O + (W - O) * (z / dw);

                // The cube containing P on the room's grid, and the face of it that the ray enters (slab test), all in
                // grid space (a rotation and offset of world space, so distances along the ray are the same).
                float3 P = mul(_WorldToGrid, float4(Pw, 1.0)).xyz;
                float3 Ow = O;
                float3 dw3 = d;
                O = mul(_WorldToGrid, float4(O, 1.0)).xyz;
                d = mul((float3x3)_WorldToGrid, d);
                float s = _Voxel;
                for (int pi = 0; pi < 4; pi++)
                    if (pi < (int)_PersonCount && _PersonVoxel > 0.0 && all(Pw >= _PersonMin[pi].xyz) && all(Pw <= _PersonMax[pi].xyz))
                        s = _PersonVoxel;
                float3 C = floor(P / s);
                // Entering effect: cubes switch on one after another.
                if (Hash31(C) > _Reveal * 1.05) discard;
                // With the room layer on, a cube the camera cannot see would only get a guessed colour, and the camera
                // picture lags the head, so such cubes showed as a moving window: drop whole cubes outside the picture.
                if (_RoomOn > 0.5 && CamPoint(mul(_GridToWorld, float4((C + 0.5) * s, 1.0)).xyz).z < 0.999) discard;
                float3 dd = d;
                dd = float3(abs(dd.x) < 1e-4 ? 1e-4 : dd.x, abs(dd.y) < 1e-4 ? 1e-4 : dd.y, abs(dd.z) < 1e-4 ? 1e-4 : dd.z);
                float3 t0 = (C * s - O) / dd;
                float3 t1 = ((C + 1.0) * s - O) / dd;
                float3 tn = min(t0, t1);
                float te = max(tn.x, max(tn.y, tn.z));
                float3 axis = (tn.x >= tn.y && tn.x >= tn.z) ? float3(1, 0, 0) : (tn.y >= tn.z ? float3(0, 1, 0) : float3(0, 0, 1));
                float3 N = -sign(dd) * axis;
                float3 H = O + d * te;
                float3 loc = (H - C * s) / s;
                float2 fuv = axis.x > 0.5 ? loc.yz : (axis.y > 0.5 ? loc.xz : loc.xy);
                fuv = saturate(fuv);
                float3 t1v = axis.y > 0.5 ? float3(1, 0, 0) : float3(0, 1, 0);
                float3 t2v = cross(N, t1v);

                // Colour per texel: each face is an 8x8 picture. Every texel samples the camera at its own world point on the
                // cube face (projected from the camera's position), so the cube carries the real scene's detail.
                float3 loc3 = loc;
                float3 pl = float3((N.x > 0.0) ? 1.0 : 0.0, (N.y > 0.0) ? 1.0 : 0.0, (N.z > 0.0) ? 1.0 : 0.0);
                float2 tc = (floor(fuv * 8.0 + 0.0) + 0.5) / 8.0;
                loc3 = axis.x > 0.5 ? float3(pl.x, tc.x, tc.y) : (axis.y > 0.5 ? float3(tc.x, pl.y, tc.y) : float3(tc.x, tc.y, pl.z));
                float3 X = mul(_GridToWorld, float4((C + loc3) * s, 1.0)).xyz;
                float3 sc = CamPoint(X);
                float3 c = float3(0.0, 0.0, 0.0);
                if (sc.z > 0.0) c = Tap(sc);
                if (sc.z < 0.99)
                {
                    float3 m = (Tap(float3(0.3, 0.3, 1)) + Tap(float3(0.7, 0.3, 1)) + Tap(float3(0.3, 0.7, 1)) + Tap(float3(0.7, 0.7, 1))) * 0.25;
                    c = lerp(m * (0.75 + 0.5 * Hash31(C)), c, sc.z);
                }

                // Closest palette colour by hue; stepped light from luminance; very bright becomes pale glass.
                float v = max(max(c.r, c.g), max(c.b, 0.04));
                float3 n = c / v;
                float lum = dot(c, float3(0.299, 0.587, 0.114));
                int best = 5;
                float bestD = 1e9;
                for (int k = 0; k < 15; k++)
                {
                    float3 d3 = (n - PAL[k]) * float3(1.0, 1.2, 1.0);
                    float dk = dot(d3, d3);
                    if (dk < bestD) { bestD = dk; best = k; }
                }
                float steps = max(_LightSteps - 1.0, 1.0);
                float tl = pow(saturate((lum - 0.03) / 0.55), 0.85);
                float level = lerp(_LightFloor, 1.0, floor(tl * steps + 0.5) / steps);
                float glass = smoothstep(0.62, 0.85, lum);
                float3 palC = lerp(PAL[best], float3(0.80, 0.93, 1.0), glass * 0.75);
                level = lerp(level, 1.0, glass);
                float3 col = lerp(palC * level, saturate(c), _Keep * (1.0 - glass * 0.6));

                // Block texture: 8x8 texels per face with a pattern per block kind (grass and leaves speckled, dirt blotchy,
                // planks in boards, stone mottled), different per cube and face.
                float2 tx = floor(fuv * 7.999);
                float aid = axis.x * 1.0 + axis.y * 2.0 + axis.z * 3.0;
                float seed = Hash31(C + aid);
                float n1 = Hash21(tx + seed * 91.0);
                float n2 = Hash21(floor(tx * 0.5) + seed * 57.0);
                float tex = 1.0;
                if (best <= 1) tex = 1.0 + (n1 - 0.5) * 0.5 + (n2 > 0.8 ? -0.18 : 0.0);
                else if (best == 2) tex = 1.0 + (n1 - 0.5) * 0.28 + (n2 - 0.5) * 0.3;
                else if (best == 3 || best == 14)
                {
                    float board = fmod(tx.y, 4.0);
                    tex = 1.0 + (n1 - 0.5) * 0.1 - (board > 2.5 ? 0.22 : 0.0);
                    if (fmod(tx.x + floor(tx.y * 0.25) * 3.0 + seed * 8.0, 8.0) < 0.5) tex *= 0.84;
                }
                else if (best == 5) tex = 1.0 + (n2 - 0.5) * 0.34 + (n1 - 0.5) * 0.12 - (n1 > 0.93 ? 0.2 : 0.0);
                else tex = 1.0 + (n1 - 0.5) * 0.12;
                col *= 1.0 + (tex - 1.0) * 0.55;

                // Face shading like the game (no outlines: the cube shape comes from shading and texture only).
                col *= FaceShade(N);

                float4 clip = mul(UNITY_MATRIX_VP, float4(Ow + dw3 * (te + _LiveMargin + _LiveMarginPerM * te), 1.0));
            #if defined(UNITY_REVERSED_Z)
                outDepth = saturate(clip.z / clip.w);
            #else
                outDepth = saturate(clip.z / clip.w * 0.5 + 0.5);
            #endif
                return fixed4(saturate(col), 1.0);
            }
            ENDCG
        }
    }
}
