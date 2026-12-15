Shader "HyperDream/CupheadToon"
{
    // The Cuphead look (1930s hand-drawn cartoon), drawn over the passthrough from the camera picture:
    //  1. Cel fills: the picture is flattened and its brightness posterised into a few flatc bands; colour is kept but
    //     faded to a warm vintage palette.
    //  2. Ink outlines: black lines along edges (brightness and colour), width and breaks vary with noise.
    //  3. Paper / gouache texture, fixed to the room's directions.
    //  4. Old film: grain, dust, vertical scratches, flicker, vignette (head-locked, like film in a projector).
    //  5. Boil: line wobble, brush texture and grain are re-drawn in steps (about 12 per second, `_BoilStep`).
    // Drawn on the inside of a sphere that follows the head position (not its rotation). Output is premultiplied alpha:
    // opaque inside the camera's view, fading out over the picture's border so the styled passthrough shows beyond it.
    Properties
    {
        _Bands ("Brightness bands", Range(2, 6)) = 5
        _BandSoft ("Band edge softness", Range(0.01, 0.4)) = 0.25
        _Sat ("Share of the real hue kept (matches the passthrough LUT)", Range(0, 1.5)) = 0.6
        _Gain ("Brightness (fixed exposure)", Range(0.5, 4)) = 1.6
        _Gamma ("Output gamma", Range(0.6, 2.2)) = 1.0
        _ToneGamma ("Shadow lift before posterising (<1 lifts)", Range(0.3, 1.5)) = 0.8
        _ToneFloor ("Brightness of the darkest band", Range(0, 0.4)) = 0.12
        _LineGain ("Ink darkness", Range(0, 1)) = 0.95
        _LineLo ("Edge strength where ink begins", Range(0, 1)) = 0.45
        _LineHi ("Edge strength where ink is full", Range(0, 1)) = 0.8
        _LineWidth ("Ink width in camera pixels", Range(0.5, 4)) = 3.0
        _ChromaEdge ("Weight of colour edges", Range(0, 3)) = 1.5
        _Wobble ("Line wobble in camera pixels", Range(0, 3)) = 0.6
        _Gap ("Share of ink that breaks up", Range(0, 0.6)) = 0.2
        _Paper ("Paper / gouache texture", Range(0, 1)) = 0.4
        _Scan ("Old-TV scan lines", Range(0, 0.5)) = 0.12
        _Grain ("Film grain", Range(0, 0.3)) = 0.04
        _Scratch ("Vertical scratches", Range(0, 1)) = 0.5
        _Dust ("Dust specks", Range(0, 1)) = 0.3
        _Flicker ("Brightness flicker", Range(0, 0.2)) = 0.0
        _Vignette ("Dark corners", Range(0, 1.5)) = 0.25
        _InkColor ("Ink colour", Color) = (0.06, 0.04, 0.05, 1)
        _FilmOnly ("1 = only the old-film layer (colour and ink come from the passthrough)", Float) = 1
        _Cartoon ("1 = flat cartoon colours from the camera picture (camera mode only)", Float) = 1
        _CartoonLevels ("Brightness levels", Range(2, 10)) = 5
        _CartoonSat ("Colour boost", Range(0.5, 3)) = 1.5
        _CartoonHue ("Colour steps (ratio step size)", Range(0.05, 0.6)) = 0.22
        _CartoonWarm ("Cream tint in the lights", Range(0, 1)) = 0.35
        _DepthToon ("1 = rubber-hose look from the headset depth (both eyes)", Float) = 0
        _ToonLine ("Depth ink width in depth texels", Range(0.5, 6)) = 2.0
        _ToonLo ("Depth step (share of distance) where ink begins", Range(0.005, 0.5)) = 0.04
        _ToonHi ("Depth step where ink is full", Range(0.01, 0.8)) = 0.10
        _ToonCrease ("Ink on creases between surfaces", Range(0, 2)) = 0.6
        _ToonShade ("Cel shadow strength", Range(0, 1)) = 0.35
        _ToonLight ("Cel highlight strength", Range(0, 1)) = 0.30
        _ToonRim ("Dark rim that rounds the shapes", Range(0, 1)) = 0.45
        _ToonFar ("Depth range (m)", Float) = 7
        _BoilStep ("Boil step (set by CupheadToon)", Float) = 0
        _Reveal ("Entering effect 0..1", Range(0, 1)) = 1
        _SceneTex ("Camera image (set by CupheadToon)", 2D) = "black" {}
        _SceneTexR ("Right camera image (set by CupheadToon)", 2D) = "black" {}
        _PanoTex ("Room memory panorama (set by CupheadToon)", 2D) = "black" {}
        _PanoOnly ("Always read the room memory (1) or only beyond the live pictures (0)", Float) = 1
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

            float _Bands, _BandSoft, _Sat, _Gain, _Gamma, _ToneGamma, _ToneFloor;
            float _LineGain, _LineLo, _LineHi, _LineWidth, _ChromaEdge, _Wobble, _Gap;
            float _Paper, _Scan, _Grain, _Scratch, _Dust, _Flicker, _Vignette;
            float _BoilStep, _Reveal, _FilmOnly;
            float _Cartoon, _CartoonLevels, _CartoonSat, _CartoonHue, _CartoonWarm;
            float _DepthToon, _ToonLine, _ToonLo, _ToonHi, _ToonCrease, _ToonShade, _ToonLight, _ToonRim, _ToonFar, _DepthOn;
            fixed4 _InkColor;

            // Camera image and where it sits in the room (set per frame by CupheadToon).
            sampler2D _SceneTex;
            float4 _SceneTex_TexelSize;
            float4x4 _CamRot;           // world direction -> camera direction (inverse of the capture rotation)
            float4 _CamA;               // picture position = (a + b * x/z, c + d * y/z)
            float _SceneOn;
            sampler2D _SceneTexR;
            float4x4 _CamRotR;
            float4 _CamAR;
            float _SceneOnR;
            static float g_useR = 0.0;      // which camera picture Tap reads (chosen per pixel in frag)
            sampler2D _PanoTex;             // room memory: camera pictures accumulated into an equirectangular panorama
            float _PanoOn;
            float _PanoOnly;
            static float g_pano = 0.0;      // 1 = Tap reads the panorama (beyond both live pictures)
            static float2 g_spxy = float2(0, 0), g_panoC = float2(0, 0), g_panoK = float2(1, 1);
            float _HyperDreamExposure;      // global, set by AutoExposure

            float Hash11(float n) { return frac(sin(n * 127.1) * 43758.5453); }
            float Hash21(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            // Smooth value noise, 0..1.
            float VNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1, 0));
                float c = Hash21(i + float2(0, 1));
                float d = Hash21(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            // Where a room direction lands in the camera picture. Returns (u, v, weight): weight is 0 outside the
            // camera's view and fades in over the picture's border, so nothing has a hard edge.
            float3 ScenePointC(float yaw01, float tanPitch, float4x4 rot, float4 ca, float on)
            {
                if (on < 0.5) return float3(0.0, 0.0, 0.0);
                float a = (yaw01 - 0.5) * 6.2831853;
                float3 dc = mul((float3x3)rot, float3(sin(a), tanPitch, cos(a)));
                float inFront = dc.z > 0.05 ? 1.0 : 0.0;
                dc.z = max(dc.z, 0.1);          // beyond / behind the camera view: clamp to the picture border
                float2 vp = float2(ca.x + ca.y * dc.x / dc.z, ca.z + ca.w * dc.y / dc.z);
                float edge = min(min(vp.x, 1.0 - vp.x), min(vp.y, 1.0 - vp.y));
                edge = max(edge, 0.0);
                return float3(clamp(vp, 0.07, 0.93), saturate(edge / 0.4) * inFront);
            }

            // The five tones of CupheadRamp (Assets/Scripts/Core/CupheadRamp.cs); keep the two in step.
            float3 Pal(float i)
            {
                if (i < 0.5) return float3(0.16, 0.10, 0.11);
                if (i < 1.5) return float3(0.36, 0.24, 0.23);
                if (i < 2.5) return float3(0.62, 0.42, 0.32);
                if (i < 3.5) return float3(0.86, 0.68, 0.48);
                return float3(1.00, 0.94, 0.78);
            }

            // The passthrough colour map works on display (sRGB) values; the project is linear, so the camera picture is
            // sampled as linear light. Bring it back to display values so both sides use the same brightness scale.
            float3 Tap(float2 uv)
            {
                float3 c;
                [branch] if (g_pano > 0.5)
                {
                    float2 pu = g_panoC + (uv - g_spxy) * g_panoK;
                    c = tex2Dlod(_PanoTex, float4(frac(pu.x), clamp(pu.y, 0.002, 0.998), 0, 0)).rgb;
                }
                else
                {
                    float4 q = float4(clamp(uv, 0.01, 0.99), 0, 0);
                    c = g_useR > 0.5 ? tex2Dlod(_SceneTexR, q).rgb : tex2Dlod(_SceneTex, q).rgb;
                }
#ifndef UNITY_COLORSPACE_GAMMA
                c = LinearToGammaSpace(c);
#endif
                return c;
            }
            // Display values (what the passthrough colour map works in) to what a linear framebuffer needs.
            float3 ToDisplayLinear(float3 c)
            {
#ifndef UNITY_COLORSPACE_GAMMA
                return GammaToLinearSpace(saturate(c));
#else
                return saturate(c);
#endif
            }

            // Put one film layer (colour, alpha) over the layers so far (premultiplied accumulation).
            void FilmOver(float3 c, float a, inout float3 acc, inout float accA)
            {
                a = saturate(a);
                acc = c * a + acc * (1.0 - a);
                accA = a + accA * (1.0 - a);
            }

            float Lum3(float3 c) { return dot(c, float3(0.299, 0.587, 0.114)); }
            float Exposure() { return _HyperDreamExposure > 0.0 ? _HyperDreamExposure : 1.0; }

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

            // Old film, head-locked, over everything: flicker, grain, scratches, dust, vignette. Premultiplied colour and
            // alpha. Does not use the camera picture at all, so it covers the whole view.
            void Film(float2 pix, float2 suv, float2 room, float bs, float reveal, out float3 fp, out float fa)
            {
                fp = float3(0, 0, 0);
                fa = 0.0;
                // Painted paper: low-contrast mottling and brush streaks fixed to the room (they stay put when the head turns),
                // so the whole view looks like gouache on paper. Static, so it adds no flicker.
                float mottle = VNoise(room * 38.0) * 0.6 + VNoise(room * 110.0) * 0.4;
                float brush = VNoise(float2(room.x * 9.0, room.y * 80.0));
                float paper = (mottle - 0.5) * 0.7 + (brush - 0.5) * 0.4;
                FilmOver(paper > 0.0 ? ToDisplayLinear(float3(1.0, 0.93, 0.8)) : ToDisplayLinear(float3(0.2, 0.1, 0.1)), abs(paper) * _Paper, fp, fa);
                float fl = (Hash11(bs * 0.5) - 0.5) * 2.0 * _Flicker;
                FilmOver(fl > 0.0 ? float3(1, 1, 1) : float3(0, 0, 0), abs(fl), fp, fa);
                float gn = Hash21(pix + bs * 17.0) - 0.5;
                FilmOver(gn > 0.0 ? float3(1, 1, 1) : float3(0, 0, 0), abs(gn) * 2.0 * _Grain, fp, fa);
                // Old TV: fine horizontal scan lines over the whole view (static, head-locked).
                float scan = 0.5 + 0.5 * cos(6.2831853 * suv.y * 300.0);
                FilmOver(ToDisplayLinear(float3(0.05, 0.03, 0.03)), scan * _Scan, fp, fa);
                // Long thin vertical scratches (the "first version" lines): up to two per drawing, any length, re-rolled with the boil.
                for (int k = 0; k < 2; k++)
                {
                    float on = step(0.55, Hash11(bs * 1.3 + k * 11.0));
                    float sx = Hash11(bs * 2.1 + k * 7.7);
                    float len = 0.25 + 0.75 * Hash11(bs * 3.3 + k * 5.1);
                    float scr = on * (1.0 - smoothstep(0.0, 0.0012, abs(suv.x - sx))) * step(suv.y, len);
                    FilmOver(ToDisplayLinear(float3(1.0, 0.95, 0.85)), scr * 0.35 * _Scratch, fp, fa);
                }
                float2 cell = floor(suv * float2(48.0, 27.0));
                float2 cf = frac(suv * float2(48.0, 27.0)) - 0.5;
                float spot = step(0.996, Hash21(cell + bs * 13.0)) * (1.0 - smoothstep(0.05, 0.22, length(cf)));
                FilmOver(ToDisplayLinear(_InkColor.rgb), spot * 0.6 * _Dust, fp, fa);
                float vig = smoothstep(0.35, 0.95, length(suv - 0.5) * 1.35);
                FilmOver(ToDisplayLinear(float3(0.12, 0.07, 0.04)), vig * _Vignette * 0.55, fp, fa);
                fa *= reveal;
                fp *= reveal;
            }

            // Rubber-hose look from the headset depth, drawn per eye so it covers both eyes and the whole depth field of view:
            // thick wobbling ink on depth steps (silhouettes) and creases, a dark inner rim that rounds shapes, and a two-step
            // cel shadow and highlight. Premultiplied colour and alpha. Takes derivatives: call outside divergent branches.
            float4 DepthToon(float3 W, float2 room, float bs)
            {
                float3 O = _WorldSpaceCameraPos;
                float4 Dp = mul(_EnvironmentDepthReprojectionMatrices[unity_StereoEyeIndex], float4(W, 1.0));
                float dw = max(abs(Dp.w), 0.001);
                float2 duv = (Dp.xy / Dp.w + 1.0) * 0.5;
                float zc = min(SampleEnvironmentDepthLinear(duv), _ToonFar);
                float3 P = O + (W - O) * (clamp(zc, 0.2, _ToonFar) / dw);
                float3 dx = ddx(P);
                float3 dy = ddy(P);
                float3 N = normalize(cross(dx, dy) + 1e-6);
                float3 V = normalize(O - P);
                N = dot(N, V) < 0.0 ? -N : N;
                float crease = length(fwidth(N));

                float lineVar = VNoise(room * 55.0 + bs * 7.3);
                float2 e = _EnvironmentDepthTexture_TexelSize.xy * _ToonLine * (0.75 + 0.5 * lineVar);
                float sil = 0.0;
                for (int k = 0; k < 8; k++)
                {
                    float an = k * 0.7853982;
                    float zn = min(SampleEnvironmentDepthLinear(duv + float2(cos(an), sin(an)) * e), _ToonFar);
                    sil = max(sil, (zn - zc) / max(zc, 0.3));
                }
                bool hit = zc < _ToonFar - 0.08;
                float ink = smoothstep(_ToonLo, max(_ToonHi, _ToonLo + 0.01), sil) * (hit ? 1.0 : 0.0);
                ink = max(ink, saturate(crease * 4.0 - 0.5) * _ToonCrease * (hit ? 1.0 : 0.0));
                ink *= step(0.12, VNoise(room * 170.0 + bs * 2.9));

                float facing = saturate(dot(N, V));
                float nl = dot(N, normalize(float3(-0.35, 0.85, -0.4)));
                float rim = (1.0 - smoothstep(0.12, 0.5, facing)) * _ToonRim;
                float shadow = (1.0 - smoothstep(0.02, 0.18, nl)) * _ToonShade;
                float light = smoothstep(0.80, 0.86, nl) * _ToonLight;

                float3 acc = float3(0, 0, 0);
                float a = 0.0;
                FilmOver(ToDisplayLinear(float3(1.0, 0.93, 0.76)), hit ? light : 0.0, acc, a);
                FilmOver(ToDisplayLinear(float3(0.22, 0.11, 0.07)), hit ? max(shadow, rim) : 0.0, acc, a);
                FilmOver(ToDisplayLinear(_InkColor.rgb), ink * _LineGain, acc, a);
                return float4(acc, a);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 centre = float3(unity_ObjectToWorld._m03, unity_ObjectToWorld._m13, unity_ObjectToWorld._m23);
                float3 d = normalize(i.wpos - centre);
                float yaw01 = atan2(d.x, d.z) * 0.15915494 + 0.5;
                float tanPitch = d.y / max(length(d.xz), 0.0001);

                // Film-only mode (the Cuphead filter): the system passthrough draws colour bands and ink over the whole view
                // (colour LUT + edge rendering), so this overlay only adds the old-film layer, with no camera picture.
                if (_FilmOnly > 0.5)
                {
                    float2 suvF = i.pos.xy / _ScreenParams.xy;
                    float2 roomF = float2(yaw01 * 6.2831853, tanPitch);
                    float rF = length(suvF - 0.5) * 1.4 + (VNoise(roomF * 30.0) - 0.5) * 0.25;
                    float revealF = 1.0 - smoothstep(_Reveal * 1.6 - 0.15, _Reveal * 1.6, rF);
                    float3 fpF;
                    float faF;
                    Film(i.pos.xy, suvF, roomF, _BoilStep, revealF, fpF, faF);
                    float4 toonF = DepthToon(i.wpos, roomF, _BoilStep);
                    toonF *= (_DepthToon > 0.5 && _DepthOn > 0.5) ? revealF : 0.0;
                    return fixed4(fpF + (1.0 - faF) * toonF.rgb, faF + (1.0 - faF) * toonF.a);
                }

                // Both eyes' cameras: each pixel reads the camera whose picture covers it best (own eye preferred), so the
                // border of one picture is filled from the other instead of a blurred backdrop.
                float3 spL = ScenePointC(yaw01, tanPitch, _CamRot, _CamA, _SceneOn);
                float3 spR = ScenePointC(yaw01, tanPitch, _CamRotR, _CamAR, _SceneOnR);
                float own = unity_StereoEyeIndex > 0 ? 1.0 : 0.0;
                float useR = spR.z + (own > 0.5 ? 0.25 : 0.0) > spL.z + (own > 0.5 ? 0.0 : 0.25) ? 1.0 : 0.0;
                g_useR = useR;
                float3 sp = useR > 0.5 ? spR : spL;
                if (_SceneOn < 0.5 && _SceneOnR < 0.5) return fixed4(0, 0, 0, 0);
                // Beyond both live pictures: read the room memory (what the cameras saw there a moment ago), same look.
                g_pano = 0.0;
                [branch] if ((sp.z < 0.04 || _PanoOnly > 0.5) && _PanoOn > 0.5)
                {
                    float2 pu = float2(yaw01, 0.5 + atan(tanPitch) * 0.31830989);
                    float pa = tex2Dlod(_PanoTex, float4(pu, 0, 0)).a;
                    g_pano = 1.0;
                    g_spxy = sp.xy;
                    g_panoC = pu;
                    g_panoK = float2(0.15915494 / _CamA.y, 0.31830989 / _CamA.w);
                    sp.z = pa;
                }
                float wCol = smoothstep(0.0, 1.0, saturate(sp.z * 4.0));   // colour: full beyond the outer 10% of the picture
                float wInk = smoothstep(0.0, 1.0, saturate(sp.z * 5.0));   // ink and paper: fade across the outer 8% only; beyond the pictures the passthrough shows

                float bs = _BoilStep;
                float2 room = float2(yaw01 * 6.2831853, tanPitch);      // room-fixed plane for texture (about 1 unit per radian)
                float2 suv = i.pos.xy / _ScreenParams.xy;               // head-locked, for the film layer
                float exposure = Exposure();

                // --- Boil: the ink lookup wobbles a little, re-rolled at each step. Fills are not displaced.
                float2 wob = (float2(VNoise(room * 90.0 + bs * 3.7), VNoise(room * 90.0 + 41.0 + bs * 5.3)) - 0.5) * 2.0;
                float lineVar = VNoise(room * 55.0 + bs * 7.3);        // thick/thin along the line
                float2 texel = _SceneTex_TexelSize.xy;
                // Beyond the camera picture the taps spread wide: a soft painted backdrop from the picture border, no ink.
                float2 o = texel * _LineWidth * (0.65 + 0.7 * lineVar) * lerp(16.0, 1.0, wInk);
                float2 uvW = sp.xy + wob * texel * _Wobble * wInk;

                // --- Five taps: centre for the fill, four wobbled ones for flattening and the edges.
                float3 c0 = Tap(sp.xy);
                float3 cr = Tap(uvW + float2(o.x, 0));
                float3 cl = Tap(uvW - float2(o.x, 0));
                float3 cu = Tap(uvW + float2(0, o.y));
                float3 cd = Tap(uvW - float2(0, o.y));
                // Wide flattening taps (separate from the ink taps) so sensor noise in dim rooms does not flip the bands.
                // Beyond the picture the taps spread over a wide area in every direction (about 9% of the picture), so the clamped border
                // row does not smear into vertical streaks.
                float2 o2 = texel * 3.5 + float2(0.09, 0.09) * (1.0 - wInk);
                float3 wide = (Tap(sp.xy + float2(o2.x, o2.y)) + Tap(sp.xy + float2(-o2.x, o2.y)) + Tap(sp.xy + float2(o2.x, -o2.y)) + Tap(sp.xy - o2)) * 0.25;
                float3 flatc = lerp(wide, (c0 + wide * 2.0 + (cr + cl + cu + cd) * 0.25) / 4.0, wInk) * exposure;   // the border pixel itself fades out beyond the picture

                // --- Cel fill: posterised brightness, real hue, faded.
                float l = Lum3(flatc);
                // Cel fill from the SAME five-tone palette and band steps as the passthrough colour map (CupheadRamp),
                // so this picture and the system passthrough around it are one continuous look with no visible border.
                float q = pow(saturate(l * _Gain), _ToneGamma) * 5.0;
                float bandIdx = min(4.0, floor(q));
                float stepAmt = smoothstep(1.0 - _BandSoft, 1.0, frac(q));
                float3 rgb = lerp(Pal(bandIdx), Pal(min(4.0, bandIdx + 1.0)), stepAmt);
                float tone = saturate(q / 5.0);
                [branch] if (_Cartoon > 0.5)
                {
                    // Flat cartoon colour: brightness in a few soft steps, colour ratios snapped to a coarse grid and boosted.
                    float lq = saturate(l * _Gain);
                    float n = _CartoonLevels;
                    float qq = lq * n;
                    float lv = (floor(qq) + smoothstep(1.0 - _BandSoft, 1.0, frac(qq))) / n;
                    float3 ratio = flatc / (l + 0.03);
                    ratio = 1.0 + (ratio - 1.0) * _CartoonSat;
                    ratio = max(round(ratio / _CartoonHue) * _CartoonHue, 0.0);
                    float3 cc = saturate(ratio * lv);
                    cc = lerp(cc, cc * float3(1.0, 0.93, 0.78) + float3(0.04, 0.02, 0.0), _CartoonWarm * lv);
                    rgb = cc;
                    tone = lv;
                }
                // Optional hint of the real hue (0 = none, so the colours match the passthrough exactly).
                if (_Cartoon < 0.5) rgb *= lerp(float3(1, 1, 1), clamp(flatc / (l + 0.04), 0.6, 1.5), _Sat);

                // --- Paper / gouache: broad mottling fixed to the room; a finer brush octave re-rolled with the boil.
                float mottle = VNoise(room * 38.0) * 0.6 + VNoise(room * 110.0) * 0.4;
                float brush = VNoise(float2(room.x * 9.0, room.y * 80.0) + bs * 0.37);
                float fibre = Hash21(floor(room * 700.0) + bs);
                rgb *= 1.0 + _Paper * ((mottle - 0.5) * 0.45 + (brush - 0.5) * 0.28 + (fibre - 0.5) * 0.1) * (0.5 + tone);

                // --- Ink outlines: brightness and colour edges, thick and thin, with small breaks.
                float gx = (Lum3(cr) - Lum3(cl)) * exposure;
                float gy = (Lum3(cu) - Lum3(cd)) * exposure;
                float chroma = length(cr - cl) + length(cu - cd);
                float edge = sqrt(gx * gx + gy * gy) + _ChromaEdge * chroma * 0.5 * exposure;
                // Camera noise looks like edges in the dark: ask for a stronger edge there.
                float lumLocal = (Lum3(cr) + Lum3(cl) + Lum3(cu) + Lum3(cd)) * 0.25 * exposure;
                float lo = _LineLo * (1.35 - 0.7 * lineVar) * (1.0 + 1.5 * (1.0 - smoothstep(0.03, 0.25, lumLocal)));
                float ink = smoothstep(lo, max(_LineHi, lo + 0.02), edge);
                ink *= step(_Gap, VNoise(room * 170.0 + bs * 2.9)) * wInk;
                rgb = lerp(rgb, _InkColor.rgb, saturate(ink * _LineGain));

                // --- Colour and ink exist only where the camera sees (and fade towards the picture's border); the old-film
                // layer below does not depend on the camera at all, so it covers the whole view with no frame.
                rgb = pow(saturate(rgb), _Gamma);
                rgb = ToDisplayLinear(rgb);

                // --- Entering effect: ink spreads from the centre of the view with a noisy edge.
                float r = length(suv - 0.5) * 1.4 + (VNoise(room * 30.0) - 0.5) * 0.25;
                float reveal = 1.0 - smoothstep(_Reveal * 1.6 - 0.15, _Reveal * 1.6, r);
                // Opaque where either camera sees; beyond both pictures it fades out so the real passthrough shows instead of a blurred backdrop.
                float alphaC = reveal * smoothstep(0.0, 0.08, sp.z);

                float3 fp;
                float fa;
                Film(i.pos.xy, suv, room, bs, reveal, fp, fa);

                float3 base = rgb * alphaC;
                return fixed4(fp + (1.0 - fa) * base, fa + (1.0 - fa) * alphaC);
            }
            ENDCG
        }

        // Writes one camera picture into the room-memory panorama (run by CupheadToon with a command buffer).
        Pass
        {
            Tags { "LightMode" = "PanoWrite" }
            Cull Off
            ZTest Always
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha

            CGPROGRAM
            #pragma vertex pvert
            #pragma fragment pfrag
            #pragma target 3.5
            #include "UnityCG.cginc"

            sampler2D _WTex;
            float4x4 _WRot;
            float4 _WA;

            struct pv2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            pv2f pvert(uint id : SV_VertexID)
            {
                pv2f o;
                float2 uv = float2((id << 1) & 2, id & 2);
                o.uv = uv;
                float y = uv.y * 2.0 - 1.0;
#if UNITY_UV_STARTS_AT_TOP
                y = -y;
#endif
                o.pos = float4(uv.x * 2.0 - 1.0, y, 0.0, 1.0);
                return o;
            }

            float4 pfrag(pv2f i) : SV_Target
            {
                float a = (i.uv.x - 0.5) * 6.2831853;
                float pitch = (i.uv.y - 0.5) * 3.14159265;
                float3 dir = float3(sin(a) * cos(pitch), sin(pitch), cos(a) * cos(pitch));
                float3 dc = mul((float3x3)_WRot, dir);
                if (dc.z < 0.05) return float4(0, 0, 0, 0);
                float2 vp = float2(_WA.x + _WA.y * dc.x / dc.z, _WA.z + _WA.w * dc.y / dc.z);
                float edge = min(min(vp.x, 1.0 - vp.x), min(vp.y, 1.0 - vp.y));
                if (edge <= 0.0) return float4(0, 0, 0, 0);
                float w = saturate(edge / 0.08);
                return float4(tex2Dlod(_WTex, float4(vp, 0, 0)).rgb, w);
            }
            ENDCG
        }
    }
}
