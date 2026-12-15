using System;

namespace HyperDream
{
    /// <summary>
    /// Opacity of the Dune World, 0..1, from the safety rules: gone within 0.5 s when the wearer is not inside the scanned room, gone
    /// at once when the toggle is off, down to 40 % within 0.5 s while the head moves faster than 1.0 m/s, back up within 1.5 s.
    /// Pure logic, no engine types.
    /// </summary>
    public static class WorldFade
    {
        public const float FastSpeed = 1.0f;
        public const float FastOpacity = 0.4f;
        public const float FallSeconds = 0.5f;
        public const float RiseSeconds = 1.5f;
        const float MaxStep = 0.1f;

        public static float Next(bool inRoom, float speed, bool enabled, float previous, float dt)
        {
            if (!enabled) return 0f;
            dt = Math.Min(Math.Max(dt, 0f), MaxStep);
            var target = !inRoom ? 0f : speed > FastSpeed ? FastOpacity : 1f;
            if (previous > target) previous = Math.Max(target, previous - dt / FallSeconds);
            else previous = Math.Min(target, previous + dt / RiseSeconds);
            return previous;
        }
    }
}
