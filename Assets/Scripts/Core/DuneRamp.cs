using System;

namespace HyperDream
{
    /// <summary>
    /// The Dune (Arrakis) colour ramp: luminance 0..1 to a warm, nearly monochrome desert palette: near black-brown shadows
    /// (never pure black), deep brown, ochre mid tones, cream-gold highlights and a pale cream white. Display-referred values,
    /// like the other ramps. Used to build the system passthrough colour map; tone shaping (exposure, lift, contrast) is
    /// <see cref="RedRamp.Tone"/>, shared by all ramps. Keep in sync with <c>FloretDuneRamp()</c> in FloretRamp.cginc (a test
    /// compares them). Starting values estimated from the reference stills; tuned on device. Pure logic, no engine types.
    /// </summary>
    public static class DuneRamp
    {
        public static readonly float[] Stops = { 0f, 0.25f, 0.55f, 0.8f, 1f };

        public static readonly float[][] Colors =
        {
            new[] { 0.06f, 0.043f, 0.030f },   // near black-brown
            new[] { 0.20f, 0.130f, 0.080f },   // deep brown
            new[] { 0.52f, 0.360f, 0.200f },   // ochre
            new[] { 0.86f, 0.680f, 0.440f },   // cream-gold
            new[] { 1.00f, 0.940f, 0.800f },   // pale cream
        };

        public static void Evaluate(float t, out float r, out float g, out float b)
        {
            t = Math.Max(0f, Math.Min(1f, t));
            var i = 0;
            while (i < Stops.Length - 2 && t > Stops[i + 1]) i++;
            var f = (t - Stops[i]) / (Stops[i + 1] - Stops[i]);
            r = Colors[i][0] + (Colors[i + 1][0] - Colors[i][0]) * f;
            g = Colors[i][1] + (Colors[i + 1][1] - Colors[i][1]) * f;
            b = Colors[i][2] + (Colors[i + 1][2] - Colors[i][2]) * f;
        }
    }
}
