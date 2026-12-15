Shader "HyperDream/TerminatorRoomGrid"
{
    // Stereo depth-driven 3D object scanner for the Terminator filter.
    // Drawn on the inside of a head-centred sphere: each eye samples its own _EnvironmentDepthTexture slice
    // so silhouettes, 3D crease/corner edges, and surface grid lines stay 100% locked to real physical geometry
    // with zero stereo parallax error. Clipped to the locked object's oriented 3D bounding box (OBB) and cut
    // cleanly above any detected supporting table/floor plane (_CutY).
    Properties
    {
        _Color ("Line colour", Color) = (0.72, 0.88, 0.94, 1)
        _Spacing ("Grid spacing (m)", Float) = 0.06
        _Progress ("Trace-on 0..1 (bottom to top)", Float) = 1
        _Fade ("Fade", Float) = 1
        _Alpha ("Opacity", Float) = 0.92
        _FarDist ("Depth range (m)", Float) = 5.0
        _EdgeStep ("Edge sample angular step", Float) = 0.012
        _DepthBorder ("Depth FOV border fade", Float) = 0.08
        _BoxCenter ("OBB world center", Vector) = (0, 0, 0, 0)
        _BoxAxisX ("OBB local X axis", Vector) = (1, 0, 0, 0)
        _BoxAxisZ ("OBB local Z axis", Vector) = (0, 0, 1, 0)
        _BoxHalf ("OBB half extents (xyz)", Vector) = (0.2, 0.2, 0.2, 0)
        _CutY ("Support plane cut height (world Y)", Float) = -100
        _ScanOn ("Active lock 0/1", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent+15" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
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

            fixed4 _Color;
            float _Spacing, _Progress, _Fade, _Alpha, _FarDist, _EdgeStep, _DepthBorder, _CutY, _ScanOn;
            float4 _BoxCenter, _BoxAxisX, _BoxAxisZ, _BoxHalf;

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

            // 9-tap trimmed depth filter to remove 320x320 quantization stairs on slanted surfaces.
            float DepthSmooth(float2 uv)
            {
                float2 e = _EnvironmentDepthTexture_TexelSize.xy;
                float c0 = min(SampleEnvironmentDepthLinear(uv), _FarDist);
                float c1 = min(SampleEnvironmentDepthLinear(uv + float2(e.x, 0.0)), _FarDist);
                float c2 = min(SampleEnvironmentDepthLinear(uv - float2(e.x, 0.0)), _FarDist);
                float c3 = min(SampleEnvironmentDepthLinear(uv + float2(0.0, e.y)), _FarDist);
                float c4 = min(SampleEnvironmentDepthLinear(uv - float2(0.0, e.y)), _FarDist);
                float c5 = min(SampleEnvironmentDepthLinear(uv + float2(e.x, e.y)), _FarDist);
                float c6 = min(SampleEnvironmentDepthLinear(uv + float2(-e.x, e.y)), _FarDist);
                float c7 = min(SampleEnvironmentDepthLinear(uv + float2(e.x, -e.y)), _FarDist);
                float c8 = min(SampleEnvironmentDepthLinear(uv + float2(-e.x, -e.y)), _FarDist);
                // Reject outlier neighbours across real depth jumps so object silhouettes stay crisp.
                float tol = max(0.04, c0 * 0.04);
                float sum = c0 * 2.0;
                float wsum = 2.0;
                float w;
                w = step(abs(c1 - c0), tol); sum += c1 * w; wsum += w;
                w = step(abs(c2 - c0), tol); sum += c2 * w; wsum += w;
                w = step(abs(c3 - c0), tol); sum += c3 * w; wsum += w;
                w = step(abs(c4 - c0), tol); sum += c4 * w; wsum += w;
                w = step(abs(c5 - c0), tol) * 0.7; sum += c5 * w; wsum += w;
                w = step(abs(c6 - c0), tol) * 0.7; sum += c6 * w; wsum += w;
                w = step(abs(c7 - c0), tol) * 0.7; sum += c7 * w; wsum += w;
                w = step(abs(c8 - c0), tol) * 0.7; sum += c8 * w; wsum += w;
                return sum / wsum;
            }

            float SurfaceAt(float3 O, float3 W, bool smoothDepth, out float3 P, out float border)
            {
                float4 D = mul(_EnvironmentDepthReprojectionMatrices[unity_StereoEyeIndex], float4(W, 1.0));
                float dw = max(abs(D.w), 0.001);
                float2 duv = (D.xy / D.w + 1.0) * 0.5;
                border = D.w > 0.0 ? saturate(min(min(duv.x, 1.0 - duv.x), min(duv.y, 1.0 - duv.y)) / _DepthBorder) : 0.0;
                float z = smoothDepth ? DepthSmooth(duv) : min(SampleEnvironmentDepthLinear(duv), _FarDist);
                z = clamp(z, 0.2, _FarDist);
                P = O + (W - O) * (z / dw);
                return z;
            }

            // World-space anti-aliased line with fixed physical thickness (no screen-derivative noise from depth stairs).
            float LinePhys(float x, float stepSize, float halfWidth)
            {
                float d = abs(frac(x / stepSize + 0.5) - 0.5) * stepSize;
                return 1.0 - smoothstep(halfWidth * 0.5, halfWidth * 1.5, d);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                if (_ScanOn < 0.5 || _Fade <= 0.001) return fixed4(0, 0, 0, 0);

                float3 O = _WorldSpaceCameraPos;
                float3 W = i.wpos;
                float3 P;
                float border;
                float z = SurfaceAt(O, W, true, P, border);
                if (border <= 0.01 || z >= _FarDist - 0.12) return fixed4(0, 0, 0, 0);

                // Clean cut above supporting table / floor plane so the table is never highlighted.
                float aboveTable = smoothstep(_CutY - 0.005, _CutY + 0.012, P.y);
                if (aboveTable <= 0.001) return fixed4(0, 0, 0, 0);

                // Strict 3D clip to the locked object's oriented bounding box (OBB).
                float3 rel = P - _BoxCenter.xyz;
                float3 lp = float3(dot(rel, _BoxAxisX.xyz), rel.y, dot(rel, _BoxAxisZ.xyz));
                float3 q = abs(lp) - _BoxHalf.xyz;
                float outDist = length(max(q, 0.0));
                float inObj = 1.0 - smoothstep(0.0, 0.018, outDist);
                if (inObj <= 0.001) return fixed4(0, 0, 0, 0);

                // Neighbouring stereo depth taps for true 3D silhouette & 90-degree crease/corner detection.
                float3 d = normalize(W - O);
                float3 T1 = normalize(cross(abs(d.y) < 0.95 ? float3(0.0, 1.0, 0.0) : float3(1.0, 0.0, 0.0), d));
                float3 T2 = cross(d, T1);
                float s = _EdgeStep * length(W - O);
                float3 Pa, Pb, Pc, Pd;
                float ba, bb, bc, bd;
                float za = SurfaceAt(O, W + T1 * s, true, Pa, ba);
                float zb = SurfaceAt(O, W - T1 * s, true, Pb, bb);
                float zc = SurfaceAt(O, W + T2 * s, true, Pc, bc);
                float zd = SurfaceAt(O, W - T2 * s, true, Pd, bd);

                // Outer depth silhouette and major 90-degree box creases (higher threshold ignores depth quantization).
                float jump = max(max(abs(za - z), abs(zb - z)), max(abs(zc - z), abs(zd - z))) / max(z, 0.25);
                float r2 = max(abs((za - z) - (z - zb)), abs((zc - z) - (z - zd))) / max(z, 0.25);
                float silEdge = smoothstep(0.06, 0.16, jump);
                float creaseEdge = smoothstep(0.045, 0.10, r2) * (1.0 - silEdge * 0.5);

                // Clean OBB-aligned 3D surface grid (no per-pixel normal switching, zero barcode noise).
                float lineHalf = max(0.0018, z * 0.0018);
                float gx = LinePhys(lp.x, _Spacing, lineHalf);
                float gy = LinePhys(lp.y, _Spacing, lineHalf);
                float gz = LinePhys(lp.z, _Spacing, lineHalf);

                // Pick dominant face orientation smoothly from smoothed surface normal in OBB space.
                float3 N = cross(Pa - Pb, Pc - Pd);
                N = dot(N, N) > 1e-10 ? normalize(N) : -d;
                float3 nLocal = abs(float3(dot(N, _BoxAxisX.xyz), N.y, dot(N, _BoxAxisZ.xyz)));
                float wTop = smoothstep(0.55, 0.85, nLocal.y);
                float wSideX = smoothstep(0.45, 0.75, nLocal.x) * (1.0 - wTop);
                float wSideZ = saturate(1.0 - wTop - wSideX);
                float grid = max(gx, gz) * wTop + max(gy, gz) * wSideX + max(gx, gy) * wSideZ;

                // Bottom-to-top Terminator scan wave over the object's height.
                float yMin = max(_BoxCenter.y - _BoxHalf.y, _CutY);
                float yMax = _BoxCenter.y + _BoxHalf.y;
                float h = saturate((P.y - yMin) / max(yMax - yMin, 0.04));
                float on = 1.0 - smoothstep(_Progress - 0.03, _Progress + 0.02, h);
                float band = exp(-pow((h - _Progress) / 0.04, 2.0)) * step(_Progress, 0.99);

                float edge = saturate(max(silEdge, creaseEdge * 0.85));
                float lines = max(edge, grid * 0.52);
                float fill = band * 0.25 + on * 0.03;
                float a = saturate(lines * on + (lines + fill) * band + fill * 0.4) * _Alpha * _Fade * inObj * aboveTable * border;
                fixed3 rgb = lerp(_Color.rgb, fixed3(1.0, 1.0, 1.0), saturate(edge * 0.55 + band * 0.65));
                return fixed4(rgb * a, a);
            }
            ENDCG
        }
    }
}
