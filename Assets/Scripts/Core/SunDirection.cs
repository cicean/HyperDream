using System;

namespace HyperDream
{
    /// <summary>
    /// The direction towards the sun in the Dune filter's relight: a unit vector fixed in the world when the filter starts, from
    /// the wearer's yaw then (so it does not move when the head turns) plus an azimuth offset, at a low elevation above the
    /// horizon. y is up. Pure logic, no engine types.
    /// </summary>
    public static class SunDirection
    {
        /// <param name="startYawDegrees">Yaw of the wearer when the filter started (0 = along +Z, turning towards +X).</param>
        /// <param name="azimuthOffsetDegrees">Sun azimuth relative to the starting view (0 = straight ahead, 90 = to the right).</param>
        /// <param name="elevationDegrees">Angle above the horizon, clamped to 1..89.</param>
        public static void Direction(float startYawDegrees, float azimuthOffsetDegrees, float elevationDegrees, out float x, out float y, out float z)
        {
            var az = (startYawDegrees + azimuthOffsetDegrees) * (float)Math.PI / 180f;
            var el = Math.Max(1f, Math.Min(89f, elevationDegrees)) * (float)Math.PI / 180f;
            var h = (float)Math.Cos(el);
            x = (float)Math.Sin(az) * h;
            y = (float)Math.Sin(el);
            z = (float)Math.Cos(az) * h;
        }
    }
}
