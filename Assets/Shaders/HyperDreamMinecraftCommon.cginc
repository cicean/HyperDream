// For HyperDream/MinecraftWorld: where a world point lands in the camera picture, the colour grade and the face
// shading. Uniforms are set by MinecraftWorld.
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

// Where a world point lands in the camera picture (taken from the camera's own position). Outside the picture the
// position is held at the nearest edge, so every block has a colour and there is one colour rule for the whole view.
float2 CamPoint(float3 X)
{
    float3 dc = mul((float3x3)_CamRot, X - _CamPos);
    if (dc.z < 0.05) return float2(0.5, 0.5);
    return clamp(float2(_CamA.x + _CamA.y * dc.x / dc.z, _CamA.z + _CamA.w * dc.y / dc.z), 0.01, 0.99);
}

float3 Tap(float2 uv) { return tex2Dlod(_SceneTex, float4(clamp(uv, 0.01, 0.99), 0, 0)).rgb; }

// Face shading like the game, by the face normal: top 1.0, front/back 0.8, sides 0.6, bottom 0.5.
float FaceShade(float3 N)
{
    return abs(N.y) > 0.5 ? (N.y > 0.0 ? 1.0 : 0.5) : (abs(N.z) > 0.5 ? 0.8 : 0.6);
}

#endif
