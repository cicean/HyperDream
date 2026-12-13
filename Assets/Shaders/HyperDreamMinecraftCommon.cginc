// Shared by HyperDream/MinecraftWorld (live cubes) and HyperDream/MinecraftRoom (scanned room blocks): where a world
// point lands in the camera picture, and the colour grade. Uniforms are set by MinecraftWorld on both materials.
#ifndef HYPERDREAM_MINECRAFT_COMMON
#define HYPERDREAM_MINECRAFT_COMMON

sampler2D _SceneTex;
float4x4 _CamRot;           // world direction -> camera direction (inverse of the capture rotation)
float3 _CamPos;             // camera position when the picture was taken
float4 _CamA;               // picture position = (a + b * x/z, c + d * y/z)
float _SceneOn;
float _Saturation, _Gain, _Gamma;
float _HyperDreamExposure;  // global, set by AutoExposure

float Hash31(float3 p) { return frac(sin(dot(p, float3(127.1, 311.7, 74.7))) * 43758.5453); }
float Exposure() { return _HyperDreamExposure > 0.0 ? _HyperDreamExposure : 1.0; }

float3 Grade(float3 c)
{
    c = saturate(pow(max(c * _Gain * pow(Exposure(), 0.6), 0.0001), _Gamma));
    float g = dot(c, float3(0.299, 0.587, 0.114));
    return saturate(lerp(float3(g, g, g), c, _Saturation));
}

// Where a world point lands in the camera picture (taken from the camera's own position). z = weight: 0 outside the
// camera's view, fading in over the picture's border.
float3 CamPoint(float3 X)
{
    if (_SceneOn < 0.5) return float3(0.0, 0.0, 0.0);
    float3 dc = mul((float3x3)_CamRot, X - _CamPos);
    if (dc.z < 0.05) return float3(0.5, 0.5, 0.0);
    float2 vp = float2(_CamA.x + _CamA.y * dc.x / dc.z, _CamA.z + _CamA.w * dc.y / dc.z);
    // Outside the picture the border colour is carried outward and fades into the average colour over a wide band, so
    // there is no visible frame where the camera view ends.
    float outside = max(max(-vp.x, vp.x - 1.0), max(-vp.y, vp.y - 1.0));
    return float3(clamp(vp, 0.01, 0.99), 1.0 - saturate(outside * 1.2));
}

float3 Tap(float3 sp) { return Grade(tex2Dlod(_SceneTex, float4(sp.xy, 0, 0)).rgb); }

// Face shading like the game, by the face normal in grid space: top 1.0, front/back 0.8, sides 0.6, bottom 0.5.
float FaceShade(float3 N)
{
    return abs(N.y) > 0.5 ? (N.y > 0.0 ? 1.0 : 0.5) : (abs(N.z) > 0.5 ? 0.8 : 0.6);
}

#endif
