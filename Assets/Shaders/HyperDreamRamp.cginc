#ifndef HYPERDREAM_RAMP_INCLUDED
#define HYPERDREAM_RAMP_INCLUDED

// Terminator-vision colour ramp: luminance 0..1 to red monochrome.
// Keep in sync with Assets/Scripts/Core/RedRamp.cs (the periphery colour map is built from that one).
// Key colours were set from the film (mid-tone mean about 130 37 35 as displayed, hue 0 to +8 degrees, green about equal to blue).
// The display applies a gamma, so the linear green and blue here are about a quarter of the displayed ratio (measured on a cast, 2026-12-10).
float3 HyperDreamRedRamp(float t)
{
    const float3 c0 = float3(0.00, 0.00, 0.00);
    const float3 c1 = float3(0.32, 0.034, 0.031);
    const float3 c2 = float3(0.80, 0.105, 0.093);
    const float3 c3 = float3(1.00, 0.250, 0.220);
    const float3 c4 = float3(1.00, 0.900, 0.860);
    t = saturate(t);
    if (t < 0.25) return lerp(c0, c1, t / 0.25);
    if (t < 0.55) return lerp(c1, c2, (t - 0.25) / 0.30);
    if (t < 0.80) return lerp(c2, c3, (t - 0.55) / 0.25);
    return lerp(c3, c4, (t - 0.80) / 0.20);
}

// Dune (Arrakis) ramp: luminance 0..1 to near black-brown, deep brown, ochre, cream-gold, pale cream. Display-referred values.
// Keep in sync with Assets/Scripts/Core/DuneRamp.cs (DuneRampTests compares the constants below with it).
float3 FloretDuneRamp(float t)
{
    const float3 d0 = float3(0.06, 0.043, 0.030);
    const float3 d1 = float3(0.20, 0.130, 0.080);
    const float3 d2 = float3(0.52, 0.360, 0.200);
    const float3 d3 = float3(0.86, 0.680, 0.440);
    const float3 d4 = float3(1.00, 0.940, 0.800);
    t = saturate(t);
    if (t < 0.25) return lerp(d0, d1, t / 0.25);
    if (t < 0.55) return lerp(d1, d2, (t - 0.25) / 0.30);
    if (t < 0.80) return lerp(d2, d3, (t - 0.55) / 0.25);
    return lerp(d3, d4, (t - 0.80) / 0.20);
}

#endif
