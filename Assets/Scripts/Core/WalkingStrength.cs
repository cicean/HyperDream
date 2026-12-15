using System;

namespace HyperDream
{
    /// <summary>
    /// How much the wearer is walking, 0..1, for the Dune filter's walking mode: it rises within 0.5 s once the head moves faster
    /// than 0.8 m/s and falls within 1.5 s once it is slower than 0.4 m/s; in between it holds. Pure logic, no engine types.
    /// </summary>
    public static class WalkingStrength
    {
        public const float StartSpeed = 0.8f;
        public const float StopSpeed = 0.4f;
        public const float RiseSeconds = 0.5f;
        public const float FallSeconds = 1.5f;
        const float MaxStep = 0.1f;      // a long frame counts as at most this long, so strength never jumps

        public static float Next(float speed, float previous, float dt)
        {
            dt = Math.Min(Math.Max(dt, 0f), MaxStep);
            if (speed > StartSpeed) previous += dt / RiseSeconds;
            else if (speed < StopSpeed) previous -= dt / FallSeconds;
            return Math.Min(1f, Math.Max(0f, previous));
        }
    }
}
