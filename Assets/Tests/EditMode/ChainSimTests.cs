using NUnit.Framework;

namespace HyperDream.Tests
{
    public class ChainSimTests
    {
        static void Run(ChainSim c, float seconds, float ax, float ay, float az, float dt = 1f / 72f)
        {
            for (var t = 0f; t < seconds; t += dt) c.Step(dt, ax, ay, az);
        }

        [Test]
        public void AtRest_HangsStraightDownFromTheAnchor()
        {
            var c = new ChainSim(6, 0.02f);
            c.Reset(0f, 1.6f, 0f);
            Run(c, 3f, 0f, 1.6f, 0f);
            for (var i = 0; i < c.Count; i++)
            {
                Assert.AreEqual(0f, c.X(i), 1e-3f);
                Assert.AreEqual(1.6f - i * 0.02f, c.Y(i), 2e-3f);
            }
        }

        [Test]
        public void LinkLengthsStayConstant_WhileTheAnchorMoves()
        {
            var c = new ChainSim(6, 0.02f);
            c.Reset(0f, 1.6f, 0f);
            for (var f = 0; f < 144; f++)
                c.Step(1f / 72f, (float)System.Math.Sin(f * 0.2) * 0.3f, 1.6f, 0f);
            for (var i = 1; i < c.Count; i++)
            {
                var dx = c.X(i) - c.X(i - 1);
                var dy = c.Y(i) - c.Y(i - 1);
                var dz = c.Z(i) - c.Z(i - 1);
                Assert.AreEqual(0.02f, (float)System.Math.Sqrt(dx * dx + dy * dy + dz * dz), 0.004f);
            }
        }

        [Test]
        public void FollowsAMovingAnchor_WithALag_ThenCatchesUp()
        {
            var c = new ChainSim(6, 0.02f);
            c.Reset(0f, 1.6f, 0f);
            // The anchor jumps 0.2 m sideways: the free end is still near the old place a moment later, then hangs under the new one.
            c.Step(1f / 72f, 0.2f, 1.6f, 0f);
            Assert.Less(c.X(5), 0.1f);
            Run(c, 3f, 0.2f, 1.6f, 0f);
            Assert.AreEqual(0.2f, c.X(5), 5e-3f);
        }

        [Test]
        public void ALongFrame_DoesNotExplode()
        {
            var c = new ChainSim(6, 0.02f);
            c.Reset(0f, 1.6f, 0f);
            c.Step(5f, 1f, 2f, 0.5f);          // a five second hitch with a big anchor move
            for (var i = 0; i < c.Count; i++)
            {
                Assert.IsFalse(float.IsNaN(c.X(i)) || float.IsNaN(c.Y(i)) || float.IsNaN(c.Z(i)));
                Assert.Less(System.Math.Abs(c.X(i) - 1f) + System.Math.Abs(c.Y(i) - 2f) + System.Math.Abs(c.Z(i) - 0.5f), 0.2f);
            }
        }

        [Test]
        public void NoStep_KeepsTheAnchorPinned()
        {
            var c = new ChainSim(4, 0.02f);
            c.Reset(0f, 1f, 0f);
            c.Step(0f, 0.5f, 1.5f, 0.1f);
            Assert.AreEqual(0.5f, c.X(0), 1e-6f);
            Assert.AreEqual(1.5f, c.Y(0), 1e-6f);
        }
    }
}
