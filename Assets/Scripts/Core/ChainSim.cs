using System;

namespace HyperDream
{
    /// <summary>
    /// A hanging chain of beads for the Dune costume's veil: node 0 is pinned to an anchor (a point on the face), the others
    /// hang from it under gravity with damping and fixed link lengths, so the chain sways and trails when the anchor moves and
    /// hangs straight when it rests. Position-based (Verlet) with a capped step, so it never explodes after a long frame.
    /// Units are metres, y is up. Pure logic, no engine types.
    /// </summary>
    public class ChainSim
    {
        public const float MaxStep = 1f / 30f;     // longer frames are split into steps of at most this size
        const int Iterations = 4;
        const float SubStep = 1f / 120f;

        readonly int count;
        readonly float link;
        readonly float[] x, y, z, px, py, pz;

        /// <param name="nodes">Number of nodes including the pinned one (at least 2).</param>
        /// <param name="linkLength">Distance between neighbouring nodes.</param>
        public ChainSim(int nodes, float linkLength)
        {
            count = Math.Max(2, nodes);
            link = Math.Max(1e-4f, linkLength);
            x = new float[count]; y = new float[count]; z = new float[count];
            px = new float[count]; py = new float[count]; pz = new float[count];
        }

        public int Count => count;
        public float LinkLength => link;
        public const float DefaultDamping = 3.5f;
        public float DampingPerSecond { get; set; } = DefaultDamping;       // share of velocity lost per second
        public float Gravity { get; set; } = 9.81f;

        public float X(int i) => x[i];
        public float Y(int i) => y[i];
        public float Z(int i) => z[i];

        /// <summary>Hang the whole chain straight down from the anchor, at rest.</summary>
        public void Reset(float ax, float ay, float az)
        {
            for (var i = 0; i < count; i++)
            {
                x[i] = px[i] = ax;
                y[i] = py[i] = ay - i * link;
                z[i] = pz[i] = az;
            }
        }

        /// <summary>Advance by dt seconds with node 0 at the given anchor.</summary>
        public void Step(float dt, float ax, float ay, float az)
        {
            if (float.IsNaN(dt) || dt <= 0f) { Pin(ax, ay, az); return; }
            dt = Math.Min(dt, 0.25f);          // a stalled frame is not simulated in full
            var remaining = dt;
            while (remaining > 1e-6f)
            {
                var h = Math.Min(SubStep, remaining);
                remaining -= h;
                Integrate(h, ax, ay, az);
            }
        }

        void Pin(float ax, float ay, float az) { x[0] = px[0] = ax; y[0] = py[0] = ay; z[0] = pz[0] = az; }

        void Integrate(float h, float ax, float ay, float az)
        {
            var keep = (float)Math.Max(0.0, 1.0 - DampingPerSecond * h);
            for (var i = 1; i < count; i++)
            {
                var vx = (x[i] - px[i]) * keep;
                var vy = (y[i] - py[i]) * keep;
                var vz = (z[i] - pz[i]) * keep;
                px[i] = x[i]; py[i] = y[i]; pz[i] = z[i];
                x[i] += vx;
                y[i] += vy - Gravity * h * h;
                z[i] += vz;
            }
            Pin(ax, ay, az);
            for (var it = 0; it < Iterations; it++)
            {
                for (var i = 1; i < count; i++)
                {
                    var dx = x[i] - x[i - 1];
                    var dy = y[i] - y[i - 1];
                    var dz = z[i] - z[i - 1];
                    var d = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
                    if (d < 1e-6f) { y[i] = y[i - 1] - link; continue; }
                    var f = (d - link) / d;
                    if (i == 1)
                    {
                        // The first link only moves its free end: node 0 is pinned.
                        x[i] -= dx * f; y[i] -= dy * f; z[i] -= dz * f;
                    }
                    else
                    {
                        x[i - 1] += dx * f * 0.5f; y[i - 1] += dy * f * 0.5f; z[i - 1] += dz * f * 0.5f;
                        x[i] -= dx * f * 0.5f; y[i] -= dy * f * 0.5f; z[i] -= dz * f * 0.5f;
                    }
                }
                Pin(ax, ay, az);
            }
        }
    }
}
