Shader "HyperDream/MinecraftWorld"
{
    // The whole view as Minecraft-style blocks, from one source: the headset's environment depth. An inside-out sphere
    // around the head gives each pixel's eye ray; depth gives the surface point on it and, from neighbouring depth, which
    // way the surface faces (up, front or side). The surface is then tiled, in place, by a world-fixed grid of block faces.
    // Past the far distance (or where depth is missing) the ray lands on a box around the wearer with the same grid.
    // Each block face is a 16x16 picture: every texel takes the real colour from the camera picture at its own place, in
    // steps, and carries the light/dark pattern of a block texture chosen by the face's colour (planks, bricks, leaves...).
    // No cube is switched on or off between frames, so nothing pops; nothing is kept between frames.
    Properties
    {
        _SceneTex ("Camera image (set by MinecraftWorld)", 2D) = "black" {}
        _GrainTex ("Light/dark grain, 16x16, grey = unchanged", 2D) = "gray" {}
        _Atlas ("Block textures, 8 x 2 tiles of 16x16", 2D) = "gray" {}
        _Voxel ("Block size in metres", Float) = 0.3
        _FarDist ("Half size of the far box around the wearer (m)", Float) = 4.5
        _Texels ("Pixels along a block face (1 = one colour per face)", Float) = 16
        _Pattern ("Block texture strength (light/dark only)", Range(0, 1)) = 0.5
        _Posterize ("Colour steps (0 = off)", Float) = 0
        _Grain ("Grain strength", Float) = 0.15
        _Edge ("Darkening of the outer pixel ring of each face", Range(0, 1)) = 0
        _Detail ("Share of each pixel's own colour (the rest is the block's average)", Range(0, 1)) = 1
        _CubeEdge ("Darkening of the outer pixel ring on depth-map cubes", Range(0, 1)) = 0.18
        _SmallScale ("Block size on small or uneven things, as a share of the flat block", Range(0.1, 1)) = 0.5
        _BlockVary ("Brightness difference between neighbouring blocks", Range(0, 0.3)) = 0.04
        _Shade ("Face shading strength", Range(0, 1)) = 0.8
        _Layers ("Depth steps per block (0 = faces lie on the real surface, 1 = whole blocks)", Float) = 1
        _YawSteps ("Directions a wall face can turn to, around the full circle", Float) = 16
        _NormalSpan ("Distance between the depth points that find the facing (m)", Float) = 0.15
        _Saturation ("Saturation", Float) = 1.0
        _Gain ("Exposure gain (times auto exposure)", Float) = 1.0
        _Gamma ("Shadow lift (lower = brighter shadows)", Float) = 0.85
        _ScanTex ("Share of the scanned block texture's own colours where the room scan says what a surface is", Range(0, 1)) = 0
        _FlatScale ("Pixel size of flat surfaces (walls, floor) as a share of the block size", Float) = 0.5
        _Reveal ("Entering effect 0..1", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Transparent+10" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        ZWrite Off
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

            sampler2D _GrainTex, _Atlas;
            float _Voxel, _FarDist, _Texels, _Pattern, _Posterize, _Grain, _Edge, _Shade, _Layers, _YawSteps, _NormalSpan, _Detail, _BlockVary, _Reveal, _SmallScale;
            float _DepthOn, _ScanTex, _ScanCount, _OccOn, _CubeEdge;
            sampler3D _OccTex;
            float4 _OccOrigin, _OccDim;
            float _FlatScale, _VolStart;
            // Room scan (set by MinecraftWorld): world -> local matrix, half extents (xyz) + side tile (w), top tile.
            float4x4 _AnchorW2L[48];
            float4 _AnchorExt[48];
            float4 _AnchorCtr[48];
            float _AnchorTop[48];
            float _TileLum[16];     // average brightness of each atlas tile (set by MinecraftWorld)

            // Depth in metres at a place in this eye's depth frame (explicit level, so it can be used inside the walk).
            float DepthLin(float2 uv)
            {
                float e = UNITY_SAMPLE_TEX2DARRAY_LOD(_EnvironmentDepthTexture, float3(uv, (float)unity_StereoEyeIndex), 0).r;
                float ndc = e * 2.0 - 1.0;
                if (ndc >= 1.0) return 10000.0;
                return _EnvironmentDepthZBufferParams.x / (ndc + _EnvironmentDepthZBufferParams.y);
            }

            // Depth with the edge errors removed: five taps in a cross, the nearest and the farthest dropped and the rest
            // averaged, so flying pixels and one-texel flicker vanish.
            float DepthAt(float2 uv)
            {
                float2 e = _EnvironmentDepthTexture_TexelSize.xy;
                float a = DepthLin(uv);
                float b = DepthLin(uv + float2(e.x, 0.0));
                float c = DepthLin(uv - float2(e.x, 0.0));
                float d = DepthLin(uv + float2(0.0, e.y));
                float f = DepthLin(uv - float2(0.0, e.y));
                float mn = min(min(min(a, b), min(c, d)), f);
                float mx = max(max(max(a, b), max(c, d)), f);
                return (a + b + c + d + f - mn - mx) / 3.0;
            }

            // Block texture for a face colour. Tiles: 0 planks, 1 stone bricks, 3 log, 5 wool, 8 black glass, 9 glass,
            // 11 glowstone, 12 leaves, 13 cobble, 15 plain.
            float PickTile(float3 c)
            {
                float mx = max(c.r, max(c.g, c.b));
                float mn = min(c.r, min(c.g, c.b));
                float y = dot(c, float3(0.299, 0.587, 0.114));
                float sat = (mx - mn) / max(mx, 0.001);
                if (y > 0.95) return 11.0;
                if (y < 0.07) return 8.0;
                if (sat < 0.2) return y > 0.25 ? 15.0 : 13.0;
                if (c.g >= c.r && c.g >= c.b) return c.r > c.g * 0.85 ? (y > 0.4 ? 0.0 : 3.0) : 12.0;   // yellow is wood
                if (c.r >= c.b) return c.g > c.b * 1.15 ? (y > 0.4 ? 0.0 : 3.0) : 5.0;                    // orange/brown is wood
                return y > 0.45 ? 9.0 : 5.0;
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
                float3 O = _WorldSpaceCameraPos;
                float3 W = i.wpos;
                float3 R = W - O;
                float3 d = normalize(R);
                float3 dd = float3(abs(d.x) < 1e-4 ? 1e-4 : d.x, abs(d.y) < 1e-4 ? 1e-4 : d.y, abs(d.z) < 1e-4 ? 1e-4 : d.z);
                float3 sgn = sign(dd);
                float s = _Voxel;

                // Where this ray leaves the far box (centred on the head, not turning with it).
                float3 head = float3(unity_ObjectToWorld[0].w, unity_ObjectToWorld[1].w, unity_ObjectToWorld[2].w);
                float3 tb = (head + sgn * _FarDist - O) / dd;
                float tBox = min(tb.x, min(tb.y, tb.z));

                // This ray in the depth frame, and how the frame moves across the screen (to reach neighbouring depth).
                float4 D = mul(_EnvironmentDepthReprojectionMatrices[unity_StereoEyeIndex], float4(W, 1.0));
                float Dw = max(D.w, 0.001);
                float2 duv = (D.xy / Dw + 1.0) * 0.5;
                float2 ax = ddx(duv), ay = ddy(duv);
                float3 Rx = ddx(R), Ry = ddy(R);
                float wx = ddx(Dw), wy = ddy(Dw);

                float tP = 1e6;
                float3 facing = d;
                float rough = 0.0;
                bool cubeHit = false;
                if (_DepthOn > 0.5 && D.w > 0.0 && all(duv > 0.01) && all(duv < 0.99))
                {
                    float z = DepthAt(duv);
                    tP = max(length(R) * z / Dw, 0.2);
                    // Which way the surface faces: four more depth points about _NormalSpan metres apart, as world points.
                    float det = ax.x * ay.y - ax.y * ay.x;
                    if (abs(det) > 1e-12)
                    {
                        float3 ux = (Rx * ay.y - Ry * ax.y) / det;         // ray change for one unit along depth u
                        float3 uy = (Ry * ax.x - Rx * ay.x) / det;         // ... along depth v
                        float wux = (wx * ay.y - wy * ax.y) / det, wuy = (wy * ax.x - wx * ay.x) / det;
                        float2 e = _EnvironmentDepthTexture_TexelSize.xy;
                        float2 q = clamp(_NormalSpan * 0.5 * Dw / (max(z, 0.2) * float2(max(length(ux), 1e-4), max(length(uy), 1e-4))), 2.0 * e, 0.06);
                        float z1 = DepthLin(duv + float2(q.x, 0.0)), z2 = DepthLin(duv - float2(q.x, 0.0));
                        float z3 = DepthLin(duv + float2(0.0, q.y)), z4 = DepthLin(duv - float2(0.0, q.y));
                        float3 P0 = R * (z / Dw);
                        float3 P1 = (R + ux * q.x) * (z1 / (Dw + wux * q.x)), P2 = (R - ux * q.x) * (z2 / (Dw - wux * q.x));
                        float3 P3 = (R + uy * q.y) * (z3 / (Dw + wuy * q.y)), P4 = (R - uy * q.y) * (z4 / (Dw - wuy * q.y));
                        // On a flat surface 1/depth changes evenly across the picture, however steeply it is seen. Where it
                        // does not, an edge lies between the points, and the side with the smaller jump is used alone.
                        float iz = 1.0 / z;
                        bool flatX = abs(1.0 / z1 + 1.0 / z2 - 2.0 * iz) < 0.03 * iz;
                        bool flatY = abs(1.0 / z3 + 1.0 / z4 - 2.0 * iz) < 0.03 * iz;
                        float3 tx = flatX ? P1 - P2 : (abs(z1 - z) < abs(z2 - z) ? P1 - P0 : P0 - P2);
                        float3 ty = flatY ? P3 - P4 : (abs(z3 - z) < abs(z4 - z) ? P3 - P0 : P0 - P4);
                        facing = cross(tx, ty);
                        rough = (flatX && flatY) ? 0.0 : 1.0;
                    }
                }

                // The face: N is the way it looks, t1 runs along it (level), t2 runs up it (or along z on floors).
                float3 N, t1, t2, H;
                float shade;

                // Furniture the room scan names (stove, cupboard, table...) is built from whole blocks inside its own box: the
                // ray is tested against the box in the object's frame, so block edges follow the object's own directions.
                // A box only counts where the real surface is at about the same distance (so it sits on the real thing).
                bool gridHit = false;
                float2 hpBox = 0.0;
                float bestT = 1e6;
                [loop]
                for (int kb = (int)_VolStart; kb < (int)_ScanCount; kb++)
                {
                    float3 ex = max(round(_AnchorExt[kb].xyz * 2.0 / s), 1.0) * s * 0.5;
                    float3 lo = mul(_AnchorW2L[kb], float4(O, 1.0)).xyz - _AnchorCtr[kb].xyz;
                    float3 ld = mul((float3x3)_AnchorW2L[kb], d);
                    ld = float3(abs(ld.x) < 1e-5 ? 1e-5 : ld.x, abs(ld.y) < 1e-5 ? 1e-5 : ld.y, abs(ld.z) < 1e-5 ? 1e-5 : ld.z);
                    float3 ta = (-ex - lo) / ld, tb2 = (ex - lo) / ld;
                    float3 tn = min(ta, tb2), tf = max(ta, tb2);
                    float tEnter = max(tn.x, max(tn.y, tn.z)), tExit = min(tf.x, min(tf.y, tf.z));
                    if (tEnter < tExit && tEnter > 0.05 && tEnter < bestT && tEnter < tBox && tEnter < tP + 0.1 && tEnter > tP - 0.5)
                    {
                        bestT = tEnter;
                        gridHit = true;
                        float3 lp = lo + ld * tEnter;
                        float3x3 l2w = transpose((float3x3)_AnchorW2L[kb]);
                        int ax = (tn.x >= tn.y && tn.x >= tn.z) ? 0 : (tn.y >= tn.z ? 1 : 2);
                        float3 nl = ax == 0 ? float3(-sign(ld.x), 0, 0) : (ax == 1 ? float3(0, -sign(ld.y), 0) : float3(0, 0, -sign(ld.z)));
                        float3 e1 = ax == 0 ? float3(0, 0, 1) : float3(1, 0, 0);
                        float3 e2 = ax == 1 ? float3(0, 0, 1) : float3(0, 1, 0);
                        H = O + d * tEnter;
                        N = normalize(mul(l2w, nl));
                        t1 = normalize(mul(l2w, e1));
                        t2 = normalize(mul(l2w, e2));
                        hpBox = float2(dot(lp + ex, e1), dot(lp + ex, e2)) / s;
                        shade = N.y > 0.7 ? 1.0 : (N.y < -0.7 ? 0.5 : 0.6 + 0.2 * abs(N.z));
                    }
                }
                if (gridHit) { }
                else if (tP < tBox - s)

                {
                    // Near: the block face lies where the surface is. Floors, ceilings and table tops are level; anything
                    // else is an upright wall face, turned to the nearest of _YawSteps directions so that walls and
                    // furniture standing at any angle in the room get square pixels.
                    float3 f = normalize(facing + 1e-6);
                    H = O + d * tP;
                    if (abs(f.y) > 0.7)
                    {
                        N = float3(0, -sgn.y, 0);
                        t1 = float3(1, 0, 0);
                        t2 = float3(0, 0, 1);
                        shade = N.y > 0.0 ? 1.0 : 0.5;
                    }
                    else
                    {
                        float stepA = 6.2831853 / max(_YawSteps, 4.0);
                        float yaw = floor(atan2(f.x, f.z) / stepA + 0.5) * stepA;
                        N = float3(sin(yaw), 0, cos(yaw));
                        if (dot(N, d) > 0.0) N = -N;
                        t1 = float3(cos(yaw), 0, -sin(yaw));
                        t2 = float3(0, 1, 0);
                        shade = 0.6 + 0.2 * abs(N.z);
                    }
                    if (_Layers > 0.5)
                    {
                        float st = s / _Layers;
                        float t = (floor(dot(H, N) / st + 0.5) * st - dot(O, N)) / min(dot(d, N), -1e-3);
                        if (t > 0.05 && abs(t - tP) < 2.0 * s) H = O + d * t;
                    }
                    // Small or uneven things (and, with a room scan, everything that is not wall, floor or ceiling) are built from
                    // whole cubes of a depth-fed 3D map: the ray walks the cells just in front of the surface and stops at the
                    // first filled one, so the cube's top and side faces are real and each eye sees them from its own place.
                    if (_OccOn > 0.5 && (rough > 0.5 || _ScanCount > 0.5))
                    {
                        float v = _OccOrigin.w;
                        float3 cellf = floor((O + d * max(0.12, tP - 0.3)) / v);
                        float3 stp = sgn;
                        float3 tD = abs(v / dd);
                        float3 tM = ((cellf + stp * 0.5 + 0.5) * v - O) / dd;
                        float tc = max(0.12, tP - 0.3);
                        [loop]
                        for (int it = 0; it < 9; it++)
                        {
                            int a = (tM.x <= tM.y && tM.x <= tM.z) ? 0 : (tM.y <= tM.z ? 1 : 2);
                            tc = a == 0 ? tM.x : (a == 1 ? tM.y : tM.z);
                            if (tc > tP + 0.1) break;
                            if (a == 0) { cellf.x += stp.x; tM.x += tD.x; } else if (a == 1) { cellf.y += stp.y; tM.y += tD.y; } else { cellf.z += stp.z; tM.z += tD.z; }
                            float3 cd = _OccDim.xyz;
                            bool inw = all(cellf >= _OccOrigin.xyz) && all(cellf < _OccOrigin.xyz + cd);
                            float oc = inw ? tex3Dlod(_OccTex, float4((cellf - floor(cellf / cd) * cd + 0.5) / cd, 0)).r : 0.0;
                            if (oc > 0.5)
                            {
                                float3 cen = (cellf + 0.5) * v;
                                bool inPlane = false;
                                for (int kp = 0; kp < (int)_VolStart; kp++)
                                {
                                    float3 lq = mul(_AnchorW2L[kp], float4(cen, 1.0)).xyz - _AnchorCtr[kp].xyz;
                                    if (abs(lq.x) <= _AnchorExt[kp].x && abs(lq.y) <= _AnchorExt[kp].y && abs(lq.z) <= _AnchorExt[kp].z + 0.1) inPlane = true;
                                }
                                if (!inPlane)
                                {
                                    cubeHit = true;
                                    H = O + d * tc;
                                    if (a == 1) { N = float3(0, -sgn.y, 0); t1 = float3(1, 0, 0); t2 = float3(0, 0, 1); shade = N.y > 0.0 ? 1.0 : 0.5; }
                                    else if (a == 0) { N = float3(-sgn.x, 0, 0); t1 = float3(0, 0, 1); t2 = float3(0, 1, 0); shade = 0.6; }
                                    else { N = float3(0, 0, -sgn.z); t1 = float3(1, 0, 0); t2 = float3(0, 1, 0); shade = 0.8; }
                                    break;
                                }
                            }
                        }
                    }
                }
                else
                {
                    // Far: a flat cell on the box wall, on a world grid along the wall.
                    bool bx = tb.x <= tb.y && tb.x <= tb.z, by = !bx && tb.y <= tb.z;
                    N = bx ? float3(-sgn.x, 0, 0) : (by ? float3(0, -sgn.y, 0) : float3(0, 0, -sgn.z));
                    t1 = bx ? float3(0, 0, 1) : float3(1, 0, 0);
                    t2 = by ? float3(0, 0, 1) : float3(0, 1, 0);
                    H = O + d * tBox;
                    shade = 0.8;
                }
                float sc = cubeHit ? _OccOrigin.w : ((gridHit || tP >= tBox - s) ? s : s * _FlatScale * lerp(1.0, _SmallScale, rough));
                float2 hp = gridHit ? hpBox : float2(dot(H, t1), dot(H, t2)) / sc;
                float2 cell = floor(hp);
                float seed = Hash31(float3(cell, dot(abs(N), float3(1.0, 2.0, 3.0))));
                // Entering effect: blocks switch on one after another.
                if (seed > _Reveal * 1.05) discard;

                float2 fuv = saturate(hp - cell);
                float n = max(_Texels, 1.0);
                float2 tq = (floor(fuv * n * 0.9999) + 0.5) / n;
                float3 corner = H - (t1 * fuv.x + t2 * fuv.y) * sc;

                // The texel's real colour, and the face's average colour (four taps at its quarter points).
                float3 own = Grade(Tap(CamPoint(corner + (t1 * tq.x + t2 * tq.y) * sc)));
                float3 mid = corner + (t1 + t2) * 0.5 * sc;
                float2 pc = CamPoint(mid);
                float2 pa = CamPoint(mid + t1 * 0.25 * sc) - pc;
                float2 pb = CamPoint(mid + t2 * 0.25 * sc) - pc;
                float3 avg = Grade((Tap(pc + pa + pb) + Tap(pc + pa - pb) + Tap(pc - pa + pb) + Tap(pc - pa - pb)) * 0.25);

                float3 c = lerp(avg, own, _Detail) * (1.0 + (frac(seed * 7.13) - 0.5) * 2.0 * (_BlockVary + rough * 0.12));

                // Block texture chosen by the face's colour; only its light/dark pattern is used, so the colour stays real.
                float tile = PickTile(avg);
                float scanned = 0.0;
                bool level = abs(N.y) > 0.5;
                for (int k = 0; k < (int)_ScanCount; k++)
                {
                    float3 lp = mul(_AnchorW2L[k], float4(H - N * 0.02, 1.0)).xyz - _AnchorCtr[k].xyz;
                    if (all(abs(lp) <= _AnchorExt[k].xyz))
                    {
                        tile = (level && N.y > 0.0 && _AnchorTop[k] >= 0.0) ? _AnchorTop[k] : _AnchorExt[k].w;
                        scanned = 1.0;
                    }
                }
                float2 tuv = (floor(fuv * 15.999) + 0.5) / 16.0;
                float4 ta = tex2Dlod(_Atlas, float4((fmod(tile, 8.0) + tuv.x) / 8.0, (1.0 - floor(tile / 8.0) + tuv.y) / 2.0, 0, 0));
                float pat = ta.a < 0.5 ? 0.75 : dot(ta.rgb, float3(0.299, 0.587, 0.114)) / max(_TileLum[(int)tile], 0.02);
                float3 base = c * lerp(1.0, clamp(pat, 0.4, 1.7), _Pattern);
                // Where the scan names the surface, show that block's own texture, lit by the real brightness.
                float3 texCol = ta.rgb * min(dot(c, float3(0.299, 0.587, 0.114)) / max(_TileLum[(int)tile], 0.02), 3.0);
                c = lerp(base, ta.a < 0.5 ? base : texCol, scanned * _ScanTex);

                // Colour in steps (brightness and tint separately, so a grey wall stays grey).
                if (_Posterize > 0.5)
                {
                    float y = max(dot(c, float3(0.299, 0.587, 0.114)), 0.001);
                    float yq = floor(sqrt(y) * _Posterize + 0.5) / _Posterize;
                    c = floor(c / y * _Posterize + 0.5) / _Posterize * yq * yq;
                }

                c *= 1.0 + (tex2Dlod(_GrainTex, float4(fuv, 0, 0)).r * (255.0 / 127.5) - 1.0) * _Grain;
                c *= lerp(1.0, shade, _Shade);
                float ring = max(abs(fuv.x - 0.5), abs(fuv.y - 0.5)) > 0.4375 ? 1.0 : 0.0;
                c *= 1.0 - (cubeHit ? _CubeEdge : _Edge * (sc < s ? 0.0 : 1.0)) * ring;
                return fixed4(saturate(c), 1.0);
            }
            ENDCG
        }
    }
}
