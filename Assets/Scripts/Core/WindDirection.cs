using System;

namespace HyperDream
{
    /// <summary>
    /// The world wind direction for the Dune filter's sand: a horizontal unit vector fixed when the filter starts, from the
    /// wearer's yaw at that moment, so it stays the same however the head turns afterwards. The wind blows across the starting
    /// view (a quarter turn from where the wearer faces), which gives the clearest streaks. Pure logic, no engine types.
    /// </summary>
    public static class WindDirection
    {
        /// <param name="startYawDegrees">Yaw of the wearer when the filter started (0 = along +Z, turning towards +X).</param>
        /// <param name="offsetDegrees">Wind direction relative to the starting view; 90 = blowing from the wearer's left to their right.</param>
        public static void FromStartYaw(float startYawDegrees, float offsetDegrees, out float x, out float z)
        {
            var a = (startYawDegrees + offsetDegrees) * (float)Math.PI / 180f;
            x = (float)Math.Sin(a);
            z = (float)Math.Cos(a);
        }
    }
}
