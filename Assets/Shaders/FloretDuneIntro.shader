// Floret/DuneIntro: the entering intro of the Dune filter, drawn on a small inside-out sphere locked to the head.
// 0..2 s: a sandworm mouth bursts out of the dunes toward the viewer in a cream haze; 2..4 s: a dark teal title card with an
// orange horizontal flare (the text itself is a TextMesh in front). Everything is procedural; _T is seconds since the start.
// The picture lives in a tangent plane in front of the eyes (x, y = tan of the angle from straight ahead), 1 unit = 45 degrees.
Shader "Floret/DuneIntro"
{
    Properties
    {
        _T ("Time", Float) = 0
        _Total ("Total seconds", Float) = 4
        _Fade ("Fade out at the end", Float) = 1
        _VideoTex ("Intro video", 2D) = "black" {}
        _UseVideo ("Show the video instead of the procedural intro", Float) = 0
        _CoverH ("Tangent of half the vertical field the video covers", Float) = 0.85
        _AspectV ("Video aspect (width / height)", Float) = 1.7778
        _Depth ("Pseudo 3D strength (uv shift per eye)", Float) = 0.012
    }
    SubShader
    {
        Tags { "Queue" = "Transparent+20" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Front
        ZWrite Off
        ZTest Always
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            float _T, _Total, _Fade, _UseVideo, _CoverH, _AspectV, _Depth;
            sampler2D _VideoTex;

            struct appdata { float4 vertex : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;       // object space is head space: z ahead, y up
                return o;
            }

            float Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
            }
            float Fbm(float2 p) { float s = 0, a = 0.5; for (int i = 0; i < 5; i++) { s += Noise(p) * a; p = p * 2.03 + 7.1; a *= 0.5; } return s; }
            float Ease(float x) { x = saturate(x); return x * x * (3 - 2 * x); }

            // The worm scene: cream sky, dune ridge, the mouth and its dust.
            float4 Worm(float2 p, float t)
            {
                float k = Ease(t / 1.9);                                   // growth of the burst
                float3 sky = lerp(float3(0.86, 0.78, 0.68), float3(0.66, 0.55, 0.44), saturate(0.5 - p.y * 0.8));
                float ridge = -0.30 - 0.06 * sin(p.x * 2.1 + 0.7) - 0.04 * Noise(p * 3.0);
                float ground = smoothstep(0.01, -0.01, p.y - ridge);
                float3 col = lerp(sky, float3(0.55, 0.40, 0.25) * (0.85 + 0.3 * Noise(p * 9)), ground);

                // the mouth: grows from a bump on the ridge into a wide ring that comes at the viewer
                float2 c = float2(0, ridge + 0.10 + 0.25 * k);
                float r = 0.06 + 0.78 * k * k;
                float2 d = (p - c) / float2(1.0, 1.1);
                float len = length(d);
                float ang = atan2(d.y, d.x);
                float teeth = Noise(float2(ang * 7.0, 0.5)) * 0.5 + 0.5 * Noise(float2(ang * 31.0, 3.0));
                float rim = r * (1.0 + 0.10 * teeth);
                float inside = smoothstep(rim, rim - 0.03, len);
                float throat = lerp(0.03, 0.2, saturate(len / max(rim, 1e-3)));
                float3 mouth = lerp(float3(0.13, 0.095, 0.07), float3(0.30, 0.22, 0.15), smoothstep(0.55, 1.0, len / max(rim, 1e-3)));
                mouth *= 0.6 + 0.5 * Noise(float2(ang * 40.0, len * 12.0 - t * 2.0));   // radial ribs pulling in
                mouth = lerp(mouth, float3(0.02, 0.015, 0.012), (1 - smoothstep(0.0, 0.5, len / max(rim, 1e-3))) * 0.9);
                col = lerp(col, mouth, inside * Ease(t / 0.5));
                float lip = smoothstep(0.05, 0.0, abs(len - rim));
                col += float3(0.18, 0.13, 0.08) * lip * 0.6 * inside;

                // dust: billows out from the mouth and turns the whole picture to cream haze
                float2 q = p * 1.8 + float2(0, -t * 0.25);
                float cloud = Fbm(q + Fbm(q * 1.7 + t * 0.2));
                float dustR = r * 1.4 + 0.25;
                float dust = smoothstep(dustR, 0.0, len) * (0.35 + 0.9 * cloud);
                dust *= Ease(t / 0.8);
                dust = saturate(dust + Ease((t - 0.9) / 1.0) * 0.55 * smoothstep(1.3, 0.0, len));
                col = lerp(col, float3(0.72, 0.62, 0.50) + 0.1 * cloud, saturate(dust) * 0.85);

                // flying grains
                float g = Noise(float2(p.x * 80 + t * 50, p.y * 80)) * step(0.985, Noise(p * 120 + floor(t * 30)));
                col += g * 0.3 * Ease(t / 0.6);
                return float4(col, 1);
            }

            // The title card: dark teal, a warm glow low in the picture, an orange anamorphic flare through the middle.
            float4 Card(float2 p, float t)
            {
                float k = Ease(t / 0.8);
                float3 col = lerp(float3(0.015, 0.035, 0.045), float3(0.035, 0.07, 0.08), saturate(p.y + 0.5));
                col += float3(0.55, 0.22, 0.05) * pow(saturate(1 - length(p * float2(0.7, 1.2) - float2(0.45, -0.55))), 3) * 0.7 * k;
                float flareY = p.y - 0.05;
                float streak = exp(-abs(flareY) * 90) * exp(-abs(p.x - 0.12) * 1.3);
                float core = exp(-length(float2((p.x - 0.12) * 3.0, flareY * 40)) * 2.0);
                col += float3(1.0, 0.55, 0.2) * streak * 1.2 * k + float3(1.0, 0.8, 0.5) * core * 1.2 * k;
                col += float3(0.9, 0.35, 0.08) * exp(-length(p - float2(0.12, 0.05)) * 3.5) * 0.35 * k;
                col += (Noise(p * 350 + t * 40) - 0.5) * 0.03;           // film grain
                return float4(col, 1);
            }

            float4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 d = normalize(i.dir);
                float2 p = d.z > 0.05 ? d.xy / d.z : float2(0, 0);        // tangent plane ahead (1 unit = 45 degrees)
                p *= 0.9;
                float behind = d.z > 0.05 ? 0.0 : 1.0;

                if (_UseVideo > 0.5)
                {
                    // The video fills the whole field (cropped at the sides or top as needed): a tangent plane ahead, head locked.
                    float2 q = d.z > 0.05 ? d.xy / d.z : float2(0, 0);
                    float2 uv = float2(q.x / (2.0 * _CoverH * _AspectV) + 0.5, q.y / (2.0 * _CoverH) + 0.5);

                    // The generator's sparkle mark (bottom right) is painted over with the picture just to its left.
                    float2 wm = float2(0.905, 0.17);
                    float wmMask = smoothstep(0.045, 0.028, length((uv - wm) * float2(1.0, 1.78)));
                    float2 uvc = lerp(uv, uv - float2(0.075, 0.0), wmMask);

                    // The whole video sits inside the view (its title and the worm must not leave it); what lies beyond its edges is
                    // filled with the edge picture itself, blurred and fading to dark, so there is no frame and no black strip.
                    float2 uvE = saturate(uvc);
                    float2 beyond = (uvc - uvE) * float2(2.0 * _CoverH * _AspectV, 2.0 * _CoverH);      // distance outside, in tan units
                    float dOut = length(beyond);
                    float2 blur = float2(0.012, 0.02) * (1.0 + 3.0 * dOut);
                    float3 edge = tex2D(_VideoTex, saturate(uvE + float2(blur.x, 0))).rgb + tex2D(_VideoTex, saturate(uvE - float2(blur.x, 0))).rgb
                                + tex2D(_VideoTex, saturate(uvE + float2(0, blur.y))).rgb + tex2D(_VideoTex, saturate(uvE - float2(0, blur.y))).rgb;
                    edge *= 0.25 * exp(-dOut * 1.8);

                    // Pseudo 3D (no depth map): a guessed depth, ground and bright dust nearer, sky far, turns into a small opposite
                    // shift per eye, so the picture has relief. Inside the video only; the extension stays flat.
                    float eye = unity_StereoEyeIndex * 2.0 - 1.0;                 // -1 left eye, +1 right eye
                    float lum = dot(tex2D(_VideoTex, uvE).rgb, float3(0.3, 0.59, 0.11));
                    float depth = saturate(0.55 * (1.0 - uvE.y) + 0.45 * lum);
                    float3 v = tex2D(_VideoTex, saturate(uvE + float2(eye * _Depth * (depth - 0.45), 0.0))).rgb;

                    float inRect = (dOut < 1e-4) ? 1.0 : 0.0;
                    float3 col = lerp(edge, v, inRect);
                    col = d.z > 0.05 ? col : float3(0.02, 0.015, 0.01);
                    col *= 1.0 - 0.3 * smoothstep(1.2, 2.2, length(q));         // a soft vignette keeps the lens edge calm
                    float af = saturate(_Fade);
                    return float4(col * af, af);
                }

                float t = _T;
                float4 c;
                float cut = smoothstep(1.85, 2.0, t);                    // a quick dip through white-hot dust at the cut
                if (t < 2.0) c = Worm(p, t); else c = Card(p, t - 2.0);
                if (t < 2.0) c.rgb = lerp(c.rgb, float3(0.02, 0.04, 0.05), cut);
                if (t >= 2.0 && t < 2.15) c.rgb = lerp(float3(0.02, 0.04, 0.05), c.rgb, (t - 2.0) / 0.15);

                c.rgb = lerp(c.rgb, float3(0.02, 0.04, 0.05), behind);
                // vignette so the edge of the lenses stays dark and calm
                c.rgb *= 1.0 - 0.45 * smoothstep(0.9, 2.0, length(p));
                float a = saturate(_Fade);
                return float4(c.rgb * a, a);
            }
            ENDCG
        }
    }
}
