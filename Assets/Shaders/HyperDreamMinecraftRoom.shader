Shader "HyperDream/MinecraftRoom"
{
    // The scanned room as Minecraft blocks (mesh built by MinecraftRoom in grid space; the object transform is the room's
    // grid). Each face shows its 16x16 block texture from the atlas, point-sampled, tinted towards the camera colour at
    // the face's centre so the room stays recognisable; face shading like the game; warm stepped light from scanned lamps.
    // Writes depth so the live cubes (HyperDream/MinecraftWorld) only appear where something is in front of the room.
    Properties
    {
        _Atlas ("Block atlas (8 x 2 tiles of 16x16)", 2D) = "white" {}
        _Voxel ("Block size in metres (set by MinecraftRoom)", Float) = 0.25
        _TexMetres ("One texture repeat in metres (1 = game scale)", Float) = 1.0
        _Tint ("Pull towards the camera colour", Range(0, 1)) = 0.25
        _LampRange ("Lamp light reach (m)", Float) = 2.5
        _LampGain ("Lamp light strength", Float) = 0.8
        _Saturation ("Saturation (camera colour)", Float) = 1.0
        _Gain ("Exposure gain (camera colour)", Float) = 1.0
        _Gamma ("Shadow lift (camera colour)", Float) = 0.85
        _Reveal ("Entering effect 0..1", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" "IgnoreProjector" = "True" }
        ZWrite On
        ZTest LEqual
        Cull Back
        Blend Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            #include "HyperDreamMinecraftCommon.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 gpos : TEXCOORD0;            // grid space (metres)
                float3 gnormal : TEXCOORD1;
                nointerpolation float tile : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _Atlas;
            float _Voxel, _TexMetres, _Tint, _LampRange, _LampGain, _Reveal;
            float4 _TileMean[16];       // average colour of each atlas tile (set by MinecraftWorld)
            float4 _Lamps[4];           // world position, w = 1 for a lamp

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.gpos = v.vertex.xyz;
                o.gnormal = v.normal;
                o.tile = v.uv.x;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 N = round(i.gnormal);
                float s = _Voxel;
                float3 g = i.gpos / s;
                float3 C = floor(g - N * 0.5);

                if (Hash31(C) > _Reveal * 1.05) discard;

                // Texel on the face: side faces keep the texture upright; mirrored sides flip u so it reads the same.
                // The texture repeats every _TexMetres (game scale) rather than every small block, so walls don't read as tiles.
                float3 t = i.gpos / max(_TexMetres, s);
                float2 f = abs(N.y) > 0.5 ? t.xz : (abs(N.x) > 0.5 ? float2(t.z * -N.x, t.y) : float2(t.x * N.z, t.y));
                float2 uv = frac(f);
                float tile = round(i.tile);
                float column = fmod(tile, 8.0);
                float row = floor(tile / 8.0);              // row 0 is the top of the image
                float2 auv = float2((column + uv.x) / 8.0, (1.0 - row + uv.y) / 2.0);
                float4 tex = tex2Dlod(_Atlas, float4(auv, 0, 0));

                // Tint towards the camera: the tile keeps its pattern but takes the real colour of that place.
                float3 X = mul(unity_ObjectToWorld, float4((C + 0.5 + N * 0.5) * s, 1.0)).xyz;
                float3 sc = CamPoint(X);
                float3 colour = tex.rgb;
                if (sc.z > 0.0)
                {
                    float3 cam = Tap(sc);
                    float3 mean = max(_TileMean[(int)tile].rgb, 0.05);
                    colour = lerp(tex.rgb, saturate(tex.rgb * cam / mean), _Tint * sc.z);
                }
                // Glass: the camera colour of this spot shows through the clear part of the tile.
                if (tex.a < 0.99)
                {
                    float3 here = CamPoint(mul(unity_ObjectToWorld, float4(i.gpos, 1.0)).xyz);
                    float3 behind = here.z > 0.0 ? Tap(here) : float3(0.5, 0.6, 0.7);
                    colour = lerp(behind, colour, tex.a);
                }

                bool glow = abs(tile - 11.0) < 0.5;
                if (!glow)
                {
                    colour *= FaceShade(N);
                    // Warm light from lamps, in steps like the game's light levels.
                    float light = 0.0;
                    for (int k = 0; k < 4; k++)
                    {
                        float dist = distance(X, _Lamps[k].xyz);
                        light = max(light, _Lamps[k].w * saturate(1.0 - dist / max(_LampRange, 0.1)));
                    }
                    light = floor(light * 6.0) / 6.0;
                    colour *= 1.0 + light * _LampGain * float3(1.0, 0.78, 0.45);
                }
                return fixed4(saturate(colour), 1.0);
            }
            ENDCG
        }
    }
}
