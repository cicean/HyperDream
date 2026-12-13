using System;

namespace HyperDream
{
    /// <summary>
    /// The Matrix colour ramp: luminance 0..1 to green monochrome (black, deep green, saturated green, yellow-green
    /// highlights, as in the reference thumbnail). Used to build the system passthrough colour map; tone shaping
    /// (exposure, lift, contrast) is RedRamp.Tone, shared by all ramps. Pure logic, no engine types.
    /// </summary>
    public static class GreenRamp
    {
        static readonly float[] Stops = { 0f, 0.25f, 0.55f, 0.8f, 1f };
        static readonly float[][] Colors =
        {
            new[] { 0.00f, 0.00f, 0.00f },
            new[] { 0.00f, 0.10f, 0.02f },
            new[] { 0.04f, 0.52f, 0.12f },
            new[] { 0.30f, 0.95f, 0.28f },
            new[] { 0.85f, 1.00f, 0.60f },
        };

        /// <summary>
        /// Raises the dark tones of a display value (0..1) by `ev` stops of light, fading out toward the mid-tones,
        /// so shadows keep detail while highlights stay where they were. Monotonic for ev up to 3.
        /// </summary>
        public static float LiftShadows(float v, float ev)
        {
            var lin = (float)Math.Pow(Math.Max(0f, Math.Min(1f, v)), 2.2);
            var w = (float)Math.Exp(-lin / 0.06f);
            lin = Math.Min(1f, lin * (1f + ((float)Math.Pow(2, ev) - 1f) * w));
            return (float)Math.Pow(lin, 1 / 2.2);
        }

        /// <summary>Matrix passthrough colour: the green ramp with shadows lifted `shadowEv` stops and bright greens boosted.</summary>
        public static void Matrix(float tone, float shadowEv, float highlightBoost, out float r, out float g, out float b)
        {
            Evaluate(tone, out r, out g, out b);
            var peak = Math.Max(r, Math.Max(g, b));
            if (peak > 0f)
            {
                var s = LiftShadows(peak, shadowEv) / peak;
                r *= s; g *= s; b *= s;
                peak *= s;
            }
            var h = Math.Max(0f, Math.Min(1f, (peak - 0.15f) / 0.45f));
            var gain = 1f + highlightBoost * h * h * (3f - 2f * h);
            r = Math.Min(1f, r * gain); g = Math.Min(1f, g * gain); b = Math.Min(1f, b * gain);
        }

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
