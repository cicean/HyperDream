using System;

namespace HyperDream
{
    /// <summary>
    /// The height field of the Arrakis desert around the room in Dune World: exactly flat (zero) inside `FlatRadius` of the room
    /// centre, so the virtual floor is the real floor, then rising smoothly into long wind-shaped dunes with a second smaller
    /// ripple scale. Deterministic, smooth, bounded by `MaxHeight`. Pure logic, no engine types.
    /// </summary>
    public static class DuneHeight
    {
        public const float MaxHeight = 28f;
        public const float RiseDistance = 60f;     // from flat to full dune height

        static float Hash(int x, int z)
        {
            unchecked
            {
                var h = (uint)(x * 374761393 + z * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xffff) / 65535f;
            }
        }

        static float Noise(float x, float z)
        {
            var xi = (int)Math.Floor(x); var zi = (int)Math.Floor(z);
            float fx = x - xi, fz = z - zi;
            fx = fx * fx * (3f - 2f * fx); fz = fz * fz * (3f - 2f * fz);
            var a = Hash(xi, zi); var b = Hash(xi + 1, zi); var c = Hash(xi, zi + 1); var d = Hash(xi + 1, zi + 1);
            return a + (b - a) * fx + (c - a) * fz + (a - b - c + d) * fx * fz;
        }

        /// <param name="windX">Unit wind direction (x, z); the dunes' crests run across it.</param>
        public static float At(float x, float z, float flatRadius, float windX, float windZ)
        {
            var r = (float)Math.Sqrt(x * x + z * z);
            if (r <= flatRadius) return 0f;
            var t = Math.Min(1f, (r - flatRadius) / RiseDistance);
            t = t * t * (3f - 2f * t);
            var along = x * windX + z * windZ;                    // position along the wind: crests are lines of constant `along`
            var warp = (Noise(x * 0.012f, z * 0.012f) - 0.5f) * 40f;
            var crest = 0.5f + 0.5f * (float)Math.Sin((along + warp) * 0.045f);       // long swells, about 140 m apart
            var shape = (float)Math.Pow(crest, 1.6);                                 // broad backs, sharper tops
            var ripple = (Noise(x * 0.35f, z * 0.35f) - 0.5f) * 0.12f;
            var big = (Noise(x * 0.01f + 5f, z * 0.01f + 9f) - 0.35f);
            var h = (shape * 0.7f + big * 0.5f) * MaxHeight * 0.6f * t + ripple * t;
            return Math.Max(-MaxHeight, Math.Min(MaxHeight, h));
        }
    }
}
